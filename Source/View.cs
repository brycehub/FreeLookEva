using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;
using Theirs = FreeIva.Settings;

namespace FreeLookEva
{
	/// <summary>
	/// First person outside. Holds where you look, puts the camera in the kerbal's head, and decides when that starts and ends.
	/// The kerbal's body follows the view: Movement.cs moves it, Hold.cs keeps it from spinning.
	/// </summary>
	[KSPAddon(KSPAddon.Startup.Flight, false)]
	public class View : MonoBehaviour
	{
		public static View Instance;
		public Settings Settings;
		public KerbalEVA Kerbal { get; private set; }
		public Quaternion Look = Quaternion.identity;
		/// <summary>There is an up and a down: yaw and pitch like walking around, no rolling.</summary>
		public bool Level { get; private set; }
		public Vector3 Up { get; private set; }
		/// <summary>You left through a hatch in space: the body goes with the view from the start, and not the other way round.</summary>
		public bool FloatingOut { get; private set; }
		public readonly Reach Reach = new Reach();
		public bool PackWanted = true;
		/// <summary>T switches it. It stays how you left it, also for the next time outside.</summary>
		public bool Sas { get { return sas; } set { sas = value; sasChosen = true; } }
		static bool sas, sasChosen;
		public float LastSteer = -10;
		public Vector2 Turning; // degrees per second, for tests: scripts have no mouse

		uint id;
		static uint remembered; // comes back to first person after a quickload
		readonly HashSet<uint> firstPerson = new HashSet<uint>(); // and after switching between vessels
		static readonly Field<InternalCamera, float> sensitivity = new Field<InternalCamera, float>("orbitSensitivity");
		static readonly Field<InternalCamera, float> insideFov = new Field<InternalCamera, float>("currentFoV");
		const float WidestView = 100, NarrowestView = 20;

		readonly Hidden hidden = new Hidden();
		Suit suit;
		Transform carrier; Quaternion carrierRotation;
		float fov, fovBefore, roll, free; // free: 0 = eyes on the body, 1 = eyes turn around the middle of the body
		bool relock, building, looking, away;
		Part menuFor; float menuAt;
		Part boarding; Vector3 boardingPosition; Quaternion boardingRotation; int boardingFrames;

		/// <summary>This kerbal is the one you're looking out of.</summary>
		public static bool Is(KerbalEVA k) { return Instance != null && k != null && ReferenceEquals(Instance.Kerbal, k); }
		public bool Controls { get { return Kerbal != null && Kerbal.Ready && Kerbal.vessel == FlightGlobals.ActiveVessel && Kerbal.vessel.isEVA; } }

		void Awake()
		{
			Instance = this;
			Settings = Settings.Load();
			if (!sasChosen) sas = Settings.Sas;
			GameEvents.onCrewOnEva.Add(GoingOut);
			GameEvents.onCrewBoardVessel.Add(GoingIn);
			GameEvents.onVesselChange.Add(OnVesselChange);
			GameEvents.OnEVAConstructionMode.Add(OnConstruction);
		}

		void OnDestroy()
		{
			GameEvents.onCrewOnEva.Remove(GoingOut);
			GameEvents.onCrewBoardVessel.Remove(GoingIn);
			GameEvents.onVesselChange.Remove(OnVesselChange);
			GameEvents.OnEVAConstructionMode.Remove(OnConstruction);
			if (Instance == this) Instance = null;
			remembered = (object)Kerbal != null ? id : 0; // the kerbal itself may be gone already
			Leave();
		}

		// ---- in and out ----

		void GoingOut(GameEvents.FromToAction<Part, Part> e)
		{
			var k = e.to == null ? null : e.to.FindModuleImplementing<KerbalEVA>();
			if (k == null) return;
			var mode = CameraManager.Instance.currentCameraMode;
			bool inside = mode == CameraManager.CameraMode.IVA || mode == CameraManager.CameraMode.Internal;
			if (Settings.FirstPerson == Start.Never || (Settings.FirstPerson == Start.FromInside && !inside)) return;

			var from = e.from == null ? null : e.from.vessel;
			bool floats = from != null && !from.LandedOrSplashed && !Falling(k.transform.position);
			if (floats) k.autoGrabLadderOnStart = false;
			// floating out you keep looking where you were looking through the hatch, and your body turns along (LeavingPatch). Otherwise KSP decides which way you face, mostly to the ladder
			Enter(k, !floats ? k.transform.rotation : inside ? FlightCamera.fetch.transform.rotation : Quaternion.AngleAxis(180, k.transform.up) * k.transform.rotation);
			FloatingOut = floats;
			if (inside && InternalCamera.Instance != null) fov = Mathf.Clamp(insideFov[InternalCamera.Instance], NarrowestView, WidestView);
			if (inside) fovBefore = FlightCamera.fetch.fovDefault;
		}

		void GoingIn(GameEvents.FromToAction<Part, Part> e)
		{
			if (Kerbal == null || e.from != Kerbal.part || e.to == null) return;
			// stay at the hatch for the moment it takes until FreeIva has you inside
			var t = FlightCamera.fetch.transform;
			boarding = e.to; boardingFrames = 0;
			boardingPosition = boarding.transform.InverseTransformPoint(t.position);
			boardingRotation = Quaternion.Inverse(boarding.transform.rotation) * t.rotation;
			firstPerson.Remove(Kerbal.part.flightID);
			Leave(true);
		}

		void OnVesselChange(Vessel v)
		{
			if (Kerbal != null && Kerbal.vessel != v && !(v != null && !v.isEVA && !Kerbal.Ready)) Leave();
			var k = v == null ? null : v.evaController;
			if (k == null || k == Kerbal || k.part == null) return;
			if (firstPerson.Contains(k.part.flightID)) Enter(k);
		}

		void OnConstruction(bool open) // needs the mouse and a view of the kerbal
		{
			if (open && Controls) { building = true; Leave(); }
			else if (!open && building) { building = false; var v = FlightGlobals.ActiveVessel; if (v != null && v.evaController != null) Enter(v.evaController); }
		}

		/// <summary>Starts looking the way the helmet faces.</summary>
		public void Enter(KerbalEVA k) { Enter(k, k.transform.rotation); }

		void Enter(KerbalEVA k, Quaternion look)
		{
			if (Kerbal != null) Leave();
			Kerbal = k; Look = look; boarding = null; carrier = null; roll = back = 0; PackWanted = true; relock = FloatingOut = false; menuFor = null;
			var c = FlightCamera.fetch;
			fov = fovBefore = c.FieldOfView;
			firstPerson.Add(id = k.part.flightID);
			Up = -FlightGlobals.getGeeForceAtPosition(k.transform.position).normalized;
			Level = HasUp(); free = Level ? 0 : 1;
			hidden.Start(k);
			if (Settings.Body || Settings.Helmet) { suit = new Suit(hidden); suit.Start(c); }
			if (!MapView.MapIsEnabled) CameraMouseLook.SetMouseLook(true);
			Debug.Log("[FreeLookEva] first person: " + k.part.partInfo.title);
		}

		/// <summary>Back to KSP's own camera.</summary>
		public void Leave(bool holdCamera = false)
		{
			if ((object)Kerbal == null) return;
			if (suit != null) { suit.Stop(); suit = null; }
			hidden.Stop();
			if (!holdCamera && Kerbal != null && Kerbal.vessel != null && Kerbal.vessel.isEVA) Kerbal.vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, false); // the outside view is all KSP's
			Kerbal = null; carrier = null;
			Reach.Clear();
			var c = FlightCamera.fetch;
			if (c == null) return;
			if (holdCamera) { c.FieldOfView = fovBefore; return; }
			Release(c);
		}

		void Release(FlightCamera c)
		{
			CameraMouseLook.SetMouseLook(false);
			if (CameraManager.Instance == null || CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Flight) return; // the flight is over, or you're inside
			c.SetFoV(fovBefore);
			// from behind the kerbal, looking the same way
			var d = Quaternion.Inverse(c.getReferenceFrame()) * (Look * Vector3.forward);
			c.camHdg = Mathf.Atan2(d.x, d.z); c.camPitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(d.y, -1, 1)), c.minPitch, c.maxPitch);
			c.ActivateUpdate();
		}

		// ---- looking around ----

		void Update()
		{
			if ((object)Kerbal != null && (Kerbal == null || Kerbal.vessel == null || !Kerbal.vessel.isEVA)) { Leave(); return; } // gone, or sitting in an outside seat
			var v = FlightGlobals.ActiveVessel;
			if (v == null) return;
			if (remembered != 0 && FlightGlobals.ready && !v.packed && (v.evaController == null || v.evaController.Ready))
			{
				if (v.evaController != null && v.evaController.part.flightID == remembered && !View.Is(v.evaController)) Enter(v.evaController);
				remembered = 0;
			}

			if (v.evaController != null && !building && GameSettings.CAMERA_MODE.GetKeyDown() && !GameSettings.MODIFIER_KEY.GetKey() && !MapView.MapIsEnabled && !FlightDriver.Pause)
			{
				if (Controls) { firstPerson.Remove(Kerbal.part.flightID); Leave(); }
				else if (v.evaController.Ready) Enter(v.evaController);
			}
			Lights(v);
			if (!Controls) return;

			if (Keys.Free && GameSettings.SAS_TOGGLE.GetKeyDown()) Sas = !Sas;
			if (Kerbal.vessel.ActionGroups[KSPActionGroup.SAS] != Sas) Kerbal.vessel.ActionGroups.SetGroup(KSPActionGroup.SAS, Sas); // for mods that look at it
			if (GameSettings.EVA_TogglePack.GetKeyDown()) PackWanted = !Kerbal.JetpackDeployed;
			else if (Settings.JetpackInSpace && PackWanted && !Level && Kerbal.HasJetpack && !Kerbal.JetpackDeployed && Eva.Floating(Kerbal)) Kerbal.ToggleJetpack();

			if (FlightDriver.Pause || MapView.MapIsEnabled) // both need the mouse, and give it back after
			{
				if (!away && looking) { CameraMouseLook.SetMouseLook(false); relock = true; }
				away = true;
				return;
			}
			away = false;
			Steer();
			looking = CameraMouseLook.MouseLocked;
			Reach.Update(this);
		}

		void Steer()
		{
			var turn = Vector2.zero;
			if (Turning != Vector2.zero) turn = Turning * Time.deltaTime;
			else if (InputLockManager.IsUnlocked(ControlTypes.CAMERACONTROLS) || CameraMouseLook.MouseLocked)
			{
				float s = InternalCamera.Instance != null ? sensitivity[InternalCamera.Instance] : 1;
				if (MouseLook()) turn += new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")) * s;
				turn += new Vector2(GameSettings.AXIS_CAMERA_HDG.GetAxis(), GameSettings.AXIS_CAMERA_PITCH.GetAxis()) * s;
				turn += new Vector2(Arrow(GameSettings.CAMERA_ORBIT_RIGHT, GameSettings.CAMERA_ORBIT_LEFT), Arrow(GameSettings.CAMERA_ORBIT_UP, GameSettings.CAMERA_ORBIT_DOWN)) * s * 20 * Time.deltaTime;
				turn *= Mathf.Clamp01(fov / 60); // steadier when zoomed in

				float wheel = GameSettings.AXIS_MOUSEWHEEL.GetAxis();
				if (wheel != 0 && !UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject()) fov = Mathf.Clamp(fov * (1 - wheel), NarrowestView, WidestView);
				if (Mouse.Middle.GetDoubleClick()) fov = FlightCamera.fetch.fovDefault;
			}
			roll = Mathf.MoveTowards(roll, Level ? 0 : Keys.Roll * Theirs.RollSpeed, Theirs.RollAcceleration * Time.deltaTime);
			if (turn != Vector2.zero || roll != 0) LastSteer = Time.time;

			if (!Level || Tumbling) { Look = Look * Quaternion.Euler(-turn.y, turn.x, roll * Time.deltaTime); return; }

			Look = Quaternion.AngleAxis(turn.x, Up) * Look;
			float pitch = Mathf.Asin(Mathf.Clamp(Vector3.Dot(Look * Vector3.forward, Up), -1, 1)) * Mathf.Rad2Deg, wanted = Mathf.Clamp(pitch + turn.y, -88, 88);
			Look = Quaternion.AngleAxis(pitch - wanted, Look * Vector3.right) * Look;
			if (Mathf.Abs(wanted) < 88.5f) Look = Quaternion.RotateTowards(Look, Quaternion.LookRotation(Look * Vector3.forward, Up), 360 * Time.deltaTime);
		}

		static float Arrow(KeyBinding plus, KeyBinding minus) { return (plus.GetKey() ? 1 : 0) - (minus.GetKey() ? 1 : 0); }

		/// <summary>
		/// Like inside: right-click switches it, and holding the button works too.
		/// A right-click on a part opens its menu instead, also on the one you're looking at, and looking around carries on when that's closed.
		/// </summary>
		bool MouseLook()
		{
			var menus = UIPartActionController.Instance;
			if (!Keys.Free && CameraMouseLook.MouseLocked) { CameraMouseLook.SetMouseLook(false); relock = true; }
			bool click = Input.GetMouseButtonDown(1), wasLocked = CameraMouseLook.MouseLocked;
			var part = Mouse.HoveredPart;
			bool onSomething = part != null || UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();
			if (click) { relock = onSomething; if (wasLocked && part != null) { menuFor = part; menuAt = Time.unscaledTime + .15f; } }
			else if (menuFor != null) // KSP ignores clicks while the mouse is locked, or doesn't, depending on who comes first
			{
				if (Time.unscaledTime < menuAt || Input.GetMouseButton(1)) return CameraMouseLook.GetMouseLook(false);
				if (menus != null && menus.windows.Count == 0) menus.SpawnPartActionWindow(menuFor);
				menuFor = null;
			}
			else if (relock && !wasLocked && Keys.Free && !Input.GetMouseButton(1) && (menus == null || menus.windows.Count == 0) && !PopupDialogOpen()) { relock = false; CameraMouseLook.SetMouseLook(true); }
			return CameraMouseLook.GetMouseLook(click && !onSomething);
		}

		static bool PopupDialogOpen() { return PopupDialogController.Instance != null && PopupDialogController.PopupDialogCanvas != null && PopupDialogController.PopupDialogCanvas.GetComponentInChildren<PopupDialog>() != null; }

		/// <summary>The RCS light next to the navball.</summary>
		void Lights(Vessel v)
		{
			if (v.evaController != null && v.evaController.Ready && v.ActionGroups[KSPActionGroup.RCS] != v.evaController.JetpackDeployed) v.ActionGroups.SetGroup(KSPActionGroup.RCS, v.evaController.JetpackDeployed);
		}

		// ---- up and down ----

		static bool Falling(Vector3 at) { return FlightGlobals.getStaticPressure(at) > 0; }

		bool HasUp()
		{
			var v = Kerbal.vessel;
			if (Kerbal.Ready && (Eva.OnGround(Kerbal) || v.LandedOrSplashed)) return true;
			if (v.mainBody == null || FlightGlobals.getGeeForceAtPosition(Kerbal.transform.position).magnitude < .05) return false;
			return Falling(Kerbal.transform.position) || (v.radarAltitude < (Level ? 1200 : 1000) && v.srfSpeed < (Level ? 250 : 200));
		}

		// ---- the camera ----

		/// <summary>Called where KSP moves its own flight camera, so everything that follows the camera stays in step.</summary>
		public void PlaceCamera(FlightCamera c)
		{
			if (boarding != null || boardingFrames > 0) { HoldAtHatch(c); return; }
			if (Kerbal == null || CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Flight) return;
			if (c.updateActive) c.DeactivateUpdate();

			Up = -((Vector3)FlightGlobals.getGeeForceAtPosition(Kerbal.transform.position)).normalized;
			Level = HasUp();
			Carry();

			var body = Kerbal.transform;
			free = Mathf.MoveTowards(free, Level || Eva.OnLadder[Kerbal] ? 0 : 1, 3 * Time.deltaTime);
			Vector3 onBody = Kerbal.isRagdoll && hidden.Head != null ? hidden.Head.position : body.TransformPoint(hidden.Eyes), around = body.position + Look * hidden.Eyes;
			c.transform.position = Vector3.Lerp(onBody, around, Kerbal.isRagdoll ? 0 : free);
			c.transform.rotation = Look;
			if (c.FieldOfView != fov) c.SetFoV(fov);
			c.transform.position -= Look * Vector3.forward * StepBack(c);
			hidden.Lamp(Look);
			if (suit != null && !MapView.MapIsEnabled) suit.Take(Kerbal, onBody, Look, Settings);
		}

		/// <summary>
		/// KSP's flight camera doesn't draw what's closer than about 20 cm, so right against a wall you'd look through it. The camera moves back inside the helmet by as much as it takes.
		/// Drawing closer things instead is no option: volumetric clouds and Scatterer work out distances from that setting, and break when it's smaller.
		/// </summary>
		float StepBack(FlightCamera c)
		{
			var cam = c.mainCamera;
			float near = cam.nearClipPlane + .02f, up = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad), side = up * cam.aspect, wanted = 0;
			var eyes = c.transform.position;
			var ahead = Look * Vector3.forward;
			RaycastHit hit;
			for (int again = 0; again < 5; ++again) // from further back the view is wider where the wall is, so look again from there
			{
				float more = 0;
				for (int x = -2; x <= 2; ++x) for (int y = -1; y <= 1; ++y)
				{
					var ray = Look * new Vector3(x * .5f * side, y * up, 1); // 1 m ahead
					if (Physics.Raycast(eyes - ahead * wanted, ray, out hit, near * ray.magnitude, Solid, QueryTriggerInteraction.Ignore)) more = Mathf.Max(more, near - hit.distance / ray.magnitude);
				}
				if (more < .002f || wanted == Furthest) break;
				wanted = Mathf.Min(wanted + more, Furthest);
			}
			if (wanted > 0 && Physics.Raycast(eyes, -ahead, out hit, wanted + .05f, Solid, QueryTriggerInteraction.Ignore)) wanted = Mathf.Max(0, hit.distance - .05f);
			return back = wanted > back ? wanted : Mathf.MoveTowards(back, wanted, Time.deltaTime);
		}
		public static readonly int Solid = (LayerUtil.DefaultEquivalent | 1 << 15) & ~(1 << 17); // parts, buildings and the ground, but not your own body
		const float Furthest = .3f; // still inside the helmet or the jetpack
		float back;

		void HoldAtHatch(FlightCamera c)
		{
			bool inside = CameraManager.Instance.currentCameraMode == CameraManager.CameraMode.IVA;
			if (boarding == null || inside || ++boardingFrames > 20)
			{
				boarding = null; boardingFrames = 0;
				if (!inside) Release(c);
				return;
			}
			c.DeactivateUpdate();
			c.transform.position = boarding.transform.TransformPoint(boardingPosition);
			c.transform.rotation = boarding.transform.rotation * boardingRotation;
		}

		/// <summary>Knocked out, and the view goes wherever the head goes. It levels out by itself once you're back up.</summary>
		bool Tumbling { get { return Settings.Tumble && Kerbal.isRagdoll && hidden.Head != null; } }

		/// <summary>KSP is still putting you in place outside, or turning you to a ladder you just grabbed.</summary>
		bool BeingTurned { get { return Kerbal.Ready ? Kerbal.fsm != null && Kerbal.fsm.CurrentState == Kerbal.st_ladder_acquire : !FloatingOut; } }

		/// <summary>What the view turns along with: your head while you fall over, your body while KSP turns that, the ladder you're on, or your own body when nothing keeps that from spinning.</summary>
		void Carry()
		{
			Transform now = null;
			if (Tumbling) now = hidden.Head;
			else if (BeingTurned) now = Kerbal.transform; // or you'd look at the back of your helmet
			else if (Eva.OnLadder[Kerbal] && Kerbal.LadderPart != null) now = Kerbal.LadderPart.transform;
			else if (!Level) now = Hold.Steady(this) ? null : Kerbal.transform;
			if (now != null && now == carrier) Look = now.rotation * Quaternion.Inverse(carrierRotation) * Look;
			carrier = now;
			if (now != null) carrierRotation = now.rotation;
			Look = Quaternion.Normalize(Look);
		}

		void OnGUI()
		{
			if (!Controls || MapView.MapIsEnabled || CameraManager.Instance.currentCameraMode != CameraManager.CameraMode.Flight) return;
			Controls_.Draw(this);
		}
	}
}

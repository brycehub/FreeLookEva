## 0.3.4

- With Lonapse installed, your kerbal's eyelids and lashes hung in front of you in first person. They're hidden now, together with the rest of the face. From the outside and in the portraits they're still there.

## 0.3.3

- Fixed the headlamp making the helmet see-through, with the ground showing dark in it. Any lamp shining on your suit did that, a ship's lights too.
- Your own headlamp doesn't shine through into the helmet anymore. It still lights up your body when you look down.

## 0.3.2

- You always start looking the way your helmet faces. Leaving a landed ship onto its ladder, you started out looking at the back of the helmet. The same goes for C from the outside view, and for grabbing a ladder from the side.
- The helmet is closed at the bottom. Zoomed out and looking down, the neck ring was missing and you could see the ground through the hole.

## 0.3.1

- The helmet stays when you look down, instead of fading. It tilts along with your head, so you still see your body through the glass.
- You look out from a bit higher in the helmet.
- No more neck ring when you look down. With the helmet on, it's underneath that.

## 0.3.0

- You're in the suit now. The helmet frames your view, and when you look down it fades and you see your own body: hands, boots and all, in whichever suit you're wearing. `body` and `helmet` in `Settings.cfg` switch them off.
- Get knocked over and the view tumbles along with your head, until you're back up. `tumble = false` keeps it level.

## 0.2.2

- FreeLookEva is its own mod now. It started as FreeBuildEVA, and this version is the same as FreeBuildEVA 0.2.2, which had everything below.
- Fixed a crash into something in space leaving the kerbal knocked out and spinning for good. Any key for moving brings them round again, and SAS stops the spin.

## 0.2.1

- Fixed the clouds for real: with Deferred installed they were blocky and smeared in first person, or covered the view. To hide the kerbal's body, the mod also hid things that Deferred and the clouds draw with.
- The crosshair is gone again.

## 0.2.0

- Volumetric clouds and Scatterer look right in first person. They went missing or covered the whole view.
- SAS can be switched off: the SAS light by the navball stayed on whatever T did. It also stays how you left it now, instead of coming back on.
- SAS only stops you from spinning, like on a ship. It no longer holds you next to a ship or brakes for a landing. `holdDistance` and `holdSpeed` are gone from `Settings.cfg`.
- A crosshair. `crosshair = false` in `Settings.cfg` hides it.

## 0.1.0

- First version: out through the hatch and back in without leaving first person, with FreeIva's controls, and SAS for the jetpack.

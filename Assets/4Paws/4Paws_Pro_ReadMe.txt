# 4Paws - Super Short Install Guide (version 1.04)

## What Is New In 1.04

- Pro: Auto mode: four-legged run after 0.5 s, stands at stop.
  Menu 4Paws/Auto (saved, off by default). With Auto on you run on two legs; keep running
  (faster than 3 m/s) for 0.5 s and you drop to four legs; slow down below 2.5 m/s and you stand up.
  The 4paws mode toggle still works as before and always wins.

## Before You Start

- Install VRChat SDK and VRCFury first.
- Use an avatar that already works correctly without 4Paws.
- Open the avatar scene before running the installer.
- Select the avatar root in Hierarchy before clicking Use Selected Avatar.
- The installer creates a backup and a patched copy. Your original avatar/controllers are not edited.

## New Installer Features

- Creates a backup of the original avatar in Assets/4Paws/Your Avatar Patched.
- Creates patched copies of the avatar and required controllers.
- Adds the patched avatar to the scene automatically at the original position +2m on Z.
- Detects existing 4Paws patched avatars and switches from Install to Modify/Update.
- Modify/Update rebuilds from the backup, so the patch is not stacked on top of an old patch.
- Optional Fix Write Defaults can be enabled for avatars that need it. Leave it Disabled unless required.

## Basic Version

Basic = always 4Paws. No on/off toggle. No camera. Includes Sit/AFK setup.

1. Select the avatar root in Hierarchy.
2. Open Tools > 4Paws Basic Installer.
3. Click Use Selected Avatar.
4. Check detected controllers, or assign Base/Action manually.
5. Optional: enable Fix Write Defaults only if your avatar needs it.
6. Click Install 4Paws Basic Patch or Modify 4Paws Basic Patch.
7. Use the new patched avatar added to the scene.

## Pro Version

Pro = 4Paws on/off toggle, Desktop camera, Sit/Tail options, AFK options.

1. Select the avatar root in Hierarchy.
2. Open Tools > 4Paws Pro Installer.
3. Click Use Selected Avatar.
4. Check detected controllers, or assign Base/Action manually.
5. Choose platform.
6. Desktop: choose Manual Camera or Auto Camera.
7. Android/Quest: camera is skipped.
8. Choose AFK mode: Sit or Tail Chasing.
9. Choose optional toggles. "Install Auto mode toggle" is on by default (1.04).
10. Optional: enable Fix Write Defaults only if your avatar needs it.
11. Click Install 4Paws Patch or Modify 4Paws Patch.
12. Use the new patched avatar added to the scene.

## Backup And Update

The installer creates:
Assets/4Paws/Your Avatar Patched/Backup_<AvatarName>_before_4Paws.prefab

Keep this file. Modify/Update needs it to rebuild the patched avatar cleanly.
If the backup is missing, use your original avatar and run a fresh install.

## If Something Breaks

- First test the original avatar without 4Paws.
- If the original avatar does not build, fix the avatar/SDK/VRCFury/GoGo Loco setup first.
- Delete the patched avatar from the scene and install again from the original or backup.
- If controllers are not detected, assign Base/Action manually before installing.
- For GoGo Loco errors about missing GoGo files, reinstall/update GoGo Loco first.
- Do not upload VRCFury test copies from Play Mode.

## Intellectual Property And License

4Paws files, animations, installer scripts, icons, documentation, and related assets are owned by HiMASTERS unless stated otherwise.
You may use 4Paws on your personal VRChat avatars.
Do not redistribute, resell, share, sublicense, leak, rip, extract, reupload, or include the product files in another package.
Commercial avatar usage, public redistribution inside completed avatar packages, or paid commissions that include 4Paws files require permission from HiMASTERS or a separate commercial license.
VRChat, VRCFury, GoGo Loco, and third-party avatars are not included and are owned by their respective creators.

## Links & Support

Discord - Support, feedback & community:
https://discord.gg/XVHqjsVc7E

TikTok - Latest updates & video showcases:
https://www.tiktok.com/@himasters_vrc

Gumroad - Free & paid avatar assets:
https://himasters.gumroad.com

All rights reserved by HiMASTERS.

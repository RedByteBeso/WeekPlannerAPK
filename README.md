# Week Planner (Android app)

## Get the APK with no setup on your PC
1. Create a free account at github.com and make a new repository.
2. Click "uploading an existing file" and drag in EVERYTHING from this folder
   (including the hidden .github folder - if your browser skips it, use GitHub Desktop or
   create the file .github/workflows/build.yml by hand and paste its contents).
3. Open the repo's **Actions** tab -> "Build APK" runs automatically (~10 min).
4. Click the finished run -> download **WeekPlanner-apk** (a zip) -> unzip -> send the .apk to your phone.
5. Open it on the phone, allow "Install unknown apps", install. Allow notifications when asked.

## Build locally instead
dotnet workload install maui-android
dotnet publish -f net8.0-android -c Release -p:AndroidPackageFormat=apk

## Customizing
Everything is in-app: tap tasks to edit, Categories (add/rename/recolor/remove), Settings (week start,
24h clock, default reminder). Code lives in Planner.cs.

# SportsAssist

A simple offline Android (and multi-platform) app for parents and coaches of kids' sports teams.

Track seasons and sports, manage player rosters (with parent contacts and medical notes), and easily export/share the roster as a CSV file so you can email it to other parents.

**All data stays on the device** — each installation is its own private instance. Perfect for coaches who currently use Excel and Word.

## Features (current)
- Multiple sports and seasons
- Full player roster with jersey, position, parent details, medical notes
- Add / edit / delete players (swipe to edit/delete)
- Export roster to CSV and share via email, WhatsApp, etc.
- Clean, simple interface designed for coaches and parents

## Building the Android APK

You need the .NET 10 MAUI Android workload installed.

```bash
dotnet publish SportsAssist/SportsAssist.csproj -f net10.0-android -c Release
```

The APK will be in `SportsAssist/bin/Release/net10.0-android/publish/` (or the usual output folder).

You can then host the APK on your website for parents to download and sideload.

## Next ideas for feedback
- Game and training attendance tracking
- Match results and simple stats
- PDF export
- Photo of player (optional)
- Multiple teams per season

Feedback from real coaches is welcome!

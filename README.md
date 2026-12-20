# SportsAssist

Offline Android app for coaches and parents of kids’ sports teams.

Track multiple sports and seasons, manage detailed player rosters, record games/training with scores and attendance, and easily export/share CSVs with other parents. **All data stays on the device.**

## Current Features
- Multiple sports & seasons
- Full player roster (jersey, position, parent contacts, emergency contact, medical notes, uniform notes)
- Add / edit / delete players (swipe actions)
- Games & Training events with date, time, location, opponent, scores, and notes
- Attendance tracking (toggle present/absent per player per event)
- Export roster and attendance to CSV and share via email / messaging apps
- Copy an entire roster to a new season
- Clean, coach-friendly interface

## Building the Android APK

Requires the .NET 10 MAUI Android workload:

```bash
dotnet publish SportsAssist/SportsAssist.csproj -f net10.0-android -c Release
```

The APK will be in the publish output folder. Host it on your website for parents to download and sideload.

## Ideas for later (based on typical coach needs)
- Player photos
- Season summary dashboard (wins, attendance %)
- Simple individual player stats (goals, etc.)
- PDF reports
- Backup/restore of the local database
- Recurring training schedule
- Push notifications / reminders (if you add a backend later)

Feedback from real coaches is very welcome!

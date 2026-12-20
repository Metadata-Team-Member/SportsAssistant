# SportsAssist

Free, offline Android app for coaches and parents of kids’ sports teams.

Track multiple sports and seasons, manage player rosters (with parent contacts and medical notes), record games/training with scores and attendance, and export/share CSVs. **All data stays on the device — nothing is sent to any server.**

## Privacy
- 100% local storage (SQLite on the phone)
- No accounts, no tracking, no analytics, no internet required
- You control all data; backup/restore is manual via file share
- Open source under MIT (or choose your license)

## Features
- Multiple sports & seasons
- Full player roster (jersey, position, parent contacts, emergency contact, medical notes, uniform notes, goals/assists)
- Games & Training events with scores and notes
- Attendance tracking + CSV export
- Season summary (record + attendance %)
- Copy roster between seasons
- Recurring training sessions
- Database backup & restore
- Share CSVs via email or messaging apps

## Building the Android APK

Requires the .NET 10 MAUI Android workload:

```bash
dotnet publish SportsAssist/SportsAssist.csproj -f net10.0-android -c Release
```

Host the resulting APK for free distribution.

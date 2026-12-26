# Poker Offline: 5 Card Draw

Open [Unity/](Unity/) in Unity **6000.3.25f1** for the current game. Open `Assets/Showdown.unity` inside that project and press Play. The [game guide](Unity/README.md) covers setup, Firebase configuration, builds and automated checks. The [version 9 store assets](store/unity-v9/) accompany this release.

## Earlier Unity project — Poker vs Dealer (Showdown)

The repository root contains the earlier Showdown game. The instructions below apply only to that project.

A free, offline casino card game: beat the dealer's five-card climb and the two regulars at the table. Play money,
always topped up — no ads, no purchases. Built with Unity 6 for Android.

### Build

Requires Unity **6000.5.8f1** with Android Build Support (the Editor's bundled SDK, NDK and JDK are used).

```sh
./scripts/unity.sh configure   # settings, UI panel asset, scene
./scripts/unity.sh test        # all EditMode tests under Unity
./scripts/unity.sh apk         # development APK  -> artifacts/android/showdown-dev.apk
./scripts/unity.sh aab         # signed release AAB -> artifacts/android/showdown-release.aab
./scripts/unity.sh mac         # Mac QA player      -> artifacts/macos/Showdown.app
```

Install the development build on a phone: `adb install -r artifacts/android/showdown-dev.apk`.

### Release

```sh
SHOWDOWN_KEYSTORE_PROPERTIES=~/AndroidKeys/pokervsdeller/credentials/keystore.properties \
SHOWDOWN_VERSION_CODE=8 SHOWDOWN_VERSION_NAME=2.0.3 ./scripts/unity.sh aab
```

`keystore.properties` holds `storeFile`, `storePassword`, `keyAlias`, `keyPassword`. The bundle must carry the upload
certificate with SHA-256 `93c9af8e…36f5` (check with the JDK's `keytool -printcert -jarfile <aab>`).
The Play release script accepts a signed bundle via `--aab`. Each upload requires a higher version code than the previous Play upload.

### Test without a device

Fast checks that need no Unity process:

```sh
scripts/domain-test.sh   # rules
scripts/game-test.sh     # state, storage, table controller
scripts/check.sh         # compile check of every assembly against Unity's real engine DLLs
```

Visual checks render a scripted scene to a PNG (780x1688, a 390x844 dp phone at 2x) in an isolated project copy, so
it never collides with an open Editor:

```sh
scripts/qa.sh mine home            # home | stats | settings | howto | stats-played
scripts/qa.sh mine table-kicker    # table-kicker | table-kicker-picked | table-climb | table-pressure
                                   # table-forge | table-bailed | table-result
```

### Existing players

The Unity build ships under the same package and signing key as the Expo build, so it updates the live listing. On the
first launch it copies the old bankroll, record, settings and daily-bonus day out of the Expo app's AsyncStorage
(`RKStorage` SQLite database) into its own storage, once. This is Android-only code and needs checking on a phone that
has the old build installed.

### Layout

See `AGENTS.md`. Store assets, ASO material and Play upload scripts live in `store/` and `scripts/`.

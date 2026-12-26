# Poker Offline: 5 Card Draw

Open this directory with Unity 6000.3.25f1, open `Assets/Showdown.unity` and press Play. The Poker menu builds Android and macOS and exports an iOS project for Xcode.

## How to play

On first launch the dealer walks you through a free hand in Miami. Follow the floating hand to keep both kings and draw three cards. Tap the dealer or her instructions to hear a step again. Skip or finish to dismiss the tutorial. Replay it from How to play → Practice with the dealer, even during a hand. Practice has its own deck and leaves your chips, XP, rewards and pending hand unchanged. An open hand takes priority at startup.

Select **Duel** to play the dealer until either side has won three hands. A split scores no point. Each room keeps its own score when you switch rooms or play another mode. The score resets when you deal a rematch. Career tracks total duels won and played. The entry is charged per hand, with the same deck, payout and XP rules as Solo.

Select Solo to play individual hands against the dealer, or add one or two computer seats. The dealer always plays. Tapping a room immediately pays its entry. Hold any cards you want and draw once. Hint selects a suggested hold without charging chips or drawing. You can change that selection. The dealer and bots use the same heuristic with only their own cards.

Every seat contributes the same amount. One shuffled 52-card deck serves the whole table without recycling discards. The best five-card hand takes the pot. Standard rank comparisons include kickers and ace-low straights. Tied winners divide the pot, starting any remainder at a random seat. The result shows the net change including bonuses. All chips are virtual.

| Room | Entry | Level | Pot with 1, 2 or 3 players plus dealer |
|---|---:|---:|---|
| Miami | 25 | 1 | 50 / 75 / 100 |
| Las Vegas | 100 | 1 | 200 / 300 / 400 |
| Monte Carlo | 500 | 3 | 1,000 / 1,500 / 2,000 |
| Dubai | 2,000 | 6 | 4,000 / 6,000 / 8,000 |

The local profile starts with 2,500 chips. Each 100 XP raises the level. A hand earns 10 XP plus 15 for an outright win and 5 for two pair or better. The level bonus pays 100 chips times the new level. Every third consecutive outright win earns an entry. The fifth win in each room earns five entries once. Three daily goals and a seven-day login cycle reset at midnight UTC. A free refill is available below 25 chips between hands.

Tap the lobby XP bar, a locked room, the Career progress bar or a hand result to open **Levels**. It shows total XP, the next chip prize and the XP earned on your last hand. A gold strip on the result shows a new level, its bonus and any room unlocked. Going back from Levels keeps the current hand or bonus offer open.

Player titles change at levels 1 (Rookie), 3 (Regular), 6 (High Roller), 10 (Pro), 20 (Ace) and 50 (Legend). Levels and chip prizes continue after Legend. Existing profiles keep their XP and see the breakdown after their next hand.

When your hand is still in contention and the last dealer card could turn a win into a loss, the reveal pauses briefly. A short list of winning ranks appears only if the possible suits agree. The comparison uses the actual last card and the undealt deck, after settlement. Tap anywhere during the draw to skip ahead. Turning animations off also skips the pause. After the draw, winning combinations glow gold and the closest competing combination has a pale blue outline. A deciding kicker is also highlighted. The dealer reacts to leads, match points, comebacks and rare hands. Tap her to hear the comparison with the next best hand or tap the speech button for a comment. The written result stays on the table when voice is off. Settings controls voice, effects and animations separately. English dialogue is pre-recorded and triggered by game events. No microphone or account is required. Progress and open hands persist locally in PlayerPrefs. Balances from earlier versions do not carry over. This build has no live multiplayer, real currency or cloud saves.

On Android and iOS, **Settings → Vibration** controls short taps on buttons and cards, plus a distinct effect for outright wins and successful bonus games. Vibration starts on and saves separately from sound and animations. Feedback depends on device support and system settings.

## Daily, hand history and table style

Open **Daily** in the lobby to play five free hands against Maya. Everyone gets the same opening hands and deck orders for that UTC date. Hold cards and draw once per hand. Each outright win earns one point, and a tie earns none. The current selection, results and score survive restarts until midnight UTC. Daily has no entry fee and does not affect XP, missions, duels, bonuses or an open room hand. After hand five, tap **View score**. Maya invites the player to challenge a friend once per UTC challenge per session, with a separate line for a perfect score. Voice off keeps the caption. Cards only suppresses the remark.

**Challenge a Friend** opens the native share sheet with a plain text message including the score, date and Google Play download link. Select Messages, WhatsApp or another installed messaging app and choose a recipient. **Copy link** copies just the store URL. **Share card** adds a 1200 × 800 PNG with Maya, the five results and a QR code for apps that drop captions. Desktop and failed mobile launches copy the invitation text. Both mobile platforms link to the Android listing. The recipient needs a build with Daily and must open it before the next UTC reset to play the same deals.

The link uses the existing package and a Google Play referrer for the `maya_daily` campaign (source `friend`, medium `referral`). After changing `DailyRun.DownloadUrl`, run `uv run Tools/invite_qr.py` and verify the exported QR against that URL. To check attribution, install the published build from the tagged Play link and check first-user acquisition in GA4 with analytics enabled. Sideloading the test APK cannot verify Play attribution.

Open **Career → Hand history** to review the newest 20 completed room hands on this device. Tap a hand to step through the deal, holds and final cards for each seat. The receipt includes entry, payout, bonuses and XP. A replay is read-only. Tracking starts with the first hand completed after this update.

Open **Style** in the lobby to preview felt, card backs, faces and four-color suits. Changes save immediately, apply to all rooms and leave hand values unchanged. **Venue** follows the current city. **Reset** restores the default table and deck.

## Evening gift and invitations

The dealer gives 100 virtual chips once per local evening. Each window runs from 8 PM until the following 8 PM. The first foreground visit outside practice credits the current gift automatically and shows a confirmation. A fresh install before 8 PM starts with that evening's gift still to come. Missed days do not accumulate. The saved window and balance are written together, separately from the daily UTC missions.

On Android and iOS, tap **Dealer notifications at 8 PM** in Rewards or Settings to opt in or out. The invitation comes from the device, works offline, and opens the game normally, including any pending hand. It uses Hebrew on Hebrew devices and English otherwise. Receiving or opening the invitation is optional. Android schedules the next local evening after each alarm, restart, app update or system time change. Android may delay delivery to conserve battery. iOS uses repeating calendar notifications. Neither platform needs a notification server.

For device testing, enable invitations before 8 PM and background the app. Check that the invitation opens the saved game and the balance increases once. Relaunch, verify the same balance, turn invitations off, and confirm there is no scheduled invitation. The gift should still arrive at the next eligible visit. The [Hebrew game plan](../design/game-plan.he.md) describes the proposed character arc and playtests.

## Maya at the table

**One Good Thing** unfolds automatically in the lobby or at a quiet table before the player holds cards. After the greeting, Maya shares one short memory. Further memories need at least 75 seconds in the lobby or at the table during the same session and fresh interaction. Leaving the game idle will not run through the story. A hint or a result takes priority. Interrupted memories can play again. No win, purchase or particular room is required.

Tap a story caption or **Meet Maya → Maya’s story** to replay the memories already shared. When Maya asks about the diner window, you can choose a light or a sign before the next memory. She remembers it in her next line and in her last drawing. She continues even if you skip the choice. The device saves the position and optional window choice. Friendly rivalry includes 31 moments. Light flirting adds one more. Just the cards pauses the story and hides the postcards. See [the story in Hebrew, including the ending](../design/maya-story.he.md).

Select **Meet Maya → Chat with Maya** for a short conversation before playing. Friendly rivalry opens her first-night-in-Vegas story. Light flirting opens with a question about poker tells. Tap **Topics** to ask about Miami after work, write a postcard together or revisit Vegas. With Light flirting selected, ask what Maya wrote about you, or offer to help with the dropped cards and ask about coffee. Tap Maya to replay her line or go back at any point.

If you ask about all 52 cards, tap the speech button with no cards held before a draw later in the same session for a follow-up. Chat replies are not saved. Just the cards removes the chat button and clears the follow-up. See the [dialogue notes and research](../design/maya-dialogue.he.md).

Tap Meet Maya on the lobby portrait or select Maya in Settings. Friendly rivalry is the default for new and existing saves. Light flirting adds occasional playful compliments. Just the cards skips the personal greetings and commentary while keeping results, hints and instructions. Tap the portrait in her profile to replay a sample. The choice is saved locally. Dealer voice can be switched off independently of the captions.

Maya comments on actual events, including the first win, three straight wins, a sweep and a comeback from 0–2. Tap the speech button to ask for a remark or tap her after a hand to hear the result again. Pair, two-pair and three-of-a-kind hints explain what to keep. The game retains one highlight on the device for a one-time greeting on the next launch. Forget this moment clears it independently of the career. Just the cards suspends new memories. No chat service, microphone or account is involved.

## Dealer bonus games

The dealer offers a free game after the first outright win, then after another two to four outright wins across all rooms and modes. Each of the 12 games appears once in random order before a new cycle begins. Consecutive invitations always differ, even across cycles and app restarts. Passing uses the offer. Split pots and practice hands do not count.

A bonus win doubles the profit from the poker pot. A 25-chip entry and a 50-chip payout earn 25 chips in profit, so the bonus can add another 25. The original payout and any level, streak and room rewards are safe. Bonus games do not change XP, duel scores or streaks. The balance and rotation are saved before the invitation. Leaving closes the offer. A completed award is saved before its animation.

| Game | How to win |
|---|---|
| High Card | Pick one of three cards to beat the dealer. Aces are high. |
| Red or Black | Predict the card’s traditional color. Hearts and diamonds count as red even with four-color suits. |
| Higher or Lower | Predict whether the second card ranks above or below the first. Equal ranks tie. |
| In or Out | Predict whether the hidden rank falls between two visible ranks or outside them. Matching an endpoint ties. |
| Quick 21 | Hit once or stand. The dealer draws once below 17. Get closer to 21 without going over. Aces count as 1 or 11. |
| Dice Duel | Reroll one die or keep both. Beat the dealer’s total. |
| Memory Match | Memorize the tiles, hide them and select two of the same suit. |
| Safe Picks | Open two of five safes without hitting the trap. |
| Follow the Ace | Track the middle ace through four swaps. With animations off, follow the written swaps. |
| Chip Count | Add the five values, hide the chips and select the sum. |
| Gold Rush | Stop the indicator in the gold zone. The pace slows with animations off. |
| Last Chip | Alternate taking one or two chips with the dealer. Take the last chip to win. |

## Table visuals

Each venue has its own panorama, rail, felt and wardrobe material. Miami pairs a palm-lined sunset with red satin. Las Vegas uses moving neon reflections and purple sequins. Monte Carlo has a sapphire lounge and blue velvet. Dubai features a city skyline, black felt and a gold lattice dress. The lobby follows the last selected venue. The tutorial stays in Miami.

A dedicated camera composites a full-height skinned 3D character over the venue. DealerModel loads a subdivided MakeHuman hm08 body fitted to Maya and adds articulated grips, corneas, hair, jewellery, clothing and a deck. The 41 transforms include the card prop. Eleven blend shapes, the pose atlas and the speech envelope drive expressions. Four CMU motion captures drive seated weight shifts, conversation and the reach over the table. The arm solver and procedural fingers keep each card aligned to the release. The optimized frontal portrait and hand textures retain the original character design. Side and rear materials are simplified. See [model and motion credits](Licenses/DealerPerformance.md) for sources and bake instructions. The dealer follows the cards and reacts to wins, losses and ties. The eyes lead the head and chest. The arm solver maintains bone lengths while the dealer breathes and shifts her weight. Each card slides out of the deck before its handoff to the table, which is projected from the two articulating fingertips. The model and render target persist through table redraws at the same size. No external animation plugin is required. Settings → Animations turns off motion, including the chip flight, neon, dealer movements and card flips. Settings → Four-color deck makes clubs green and diamonds blue while keeping the suit symbols. Both preferences persist.

The layered rooms use the original artwork with animated lighting and background guests. Miami has gliding birds, wind and sea reflections. Las Vegas has a moving wheel and searchlight. Monte Carlo has crystal glints and passing harbour lights. Dubai has a skyline light show and fireworks. The panorama plays when entering a new table from the lobby. The flights and landings of cards and chips are calculated from elapsed time.

A full house adds a warm pool of light, four of a kind adds particles, and a royal flush adds a longer edge-light celebration. The effects use the result already computed by the game. They never delay the next hand.

## Firebase and Google Analytics 4

The mobile builds use [Firebase dellervsuser](https://console.firebase.google.com/project/dellervsuser/overview) and [GA4 property 571595391](https://analytics.google.com/analytics/web/#/p571595391/reports/intelligenthome). Android stream 16631722951 and iOS stream 16631709203 both use `com.micorlov.pokervsdealer`. Unity Editor and macOS do not send analytics. Before exporting a mobile build, download the matching client configuration from Firebase and save it as `Unity/Firebase/google-services.json` for Android or `Unity/Firebase/GoogleService-Info.plist` for iOS, relative to the repository root. Git ignores these local files. Use Xcode with Swift Package Manager for the iOS build.

For an individual installation, open **Explore → Template gallery → User explorer** in GA4 and select the effective user ID to inspect its timeline. Reinstalls and identifier resets can create separate histories. For a breakdown in standard reports, register the desired event parameters as event-scoped custom definitions in Admin. DebugView shows individual events during device testing.

| Events | What to examine |
|---|---|
| `game_open`, `game_screen` | Level, career hands, chip balance, pending hand at launch and screen changes via `game_view` |
| `tutorial_begin`, `tutorial_skip`, `tutorial_complete` | First practice or replay, last step reached |
| `hand_start`, `hint_used`, `hand_complete` | Room, mode, entry, number held, outcome, rank, payout, bonus, streak, wins, XP and remaining chips |
| `duel_complete`, `level_up` | Final duel score and new level |
| `bonus_offer`, `bonus_start`, `bonus_complete` | Bonus game, outcome and chip award |
| `daily_hand`, `daily_complete`, `reward_claim` | Challenge progress, wins, reward source and chips |
| `daily_invite_view`, `daily_invite_tap`, `daily_invite_open` | First score view per challenge per session, share tap and native sheet launch. All include `wins`. Tap and open include `content_type` of `link` or `card`. Closing the sheet without sending still counts as an open. |
| `daily_invite_copy` | Score and `method` of `button` for a copied link or `fallback` for the complete invitation. No clipboard contents, recipient or message are logged. |

Firebase processes an app instance ID, device and session information and approximate location. The game sends no name, email, advertising ID in its event payload, exact location, raw cards, conversations or save file. Analytics ad storage, ad user data and personalization are denied. AdMob has a separate consent flow.

The launch policy in `Assets/Game/Analytics.cs` uses Android network country or the iOS storefront locally. These signals can be unavailable or differ from the player's physical location. The current policy asks in the EEA, UK and Switzerland, enables measurement automatically in the US and leaves it off elsewhere or with no country signal. This is a configurable market policy. Review target markets, privacy disclosures and store declarations before distribution.

**Settings → Analytics** allows a player to opt in or out everywhere. A saved decision overrides the country default. Declining still opens the tutorial or restores a pending hand. Revoking consent disables collection and resets local analytics data without deleting career progress or historical server reports.

On a test Android device use `adb shell setprop debug.firebase.analytics.app com.micorlov.pokervsdealer` and relaunch. Disable the test flag with `adb shell setprop debug.firebase.analytics.app .none.` afterward. On iOS add `-FIRDebugEnabled` to the Xcode launch arguments for testing, then use `-FIRDebugDisabled`. Verify the absence of game events before a required choice and after refusal, then allow collection and check the tutorial, lobby and first hand in DebugView.

## Android advertising

The Android build uses the original Poker vs Dealer AdMob application and ad units. After the tutorial, Google UMP updates consent and shows the required form before the first ad request. When Google requires a privacy entry point, open Settings → Ad privacy. Without consent to request ads or a working network, the game remains playable.

The adaptive banner appears only on the lobby, Rewards and Career (statistics) screens. Its SDK refresh pauses on other screens. The banner_main unit uses Google optimized automatic refresh in AdMob. Interstitial preloading is independent of banner visibility.

Only result buttons can trigger an interstitial. Both five completed career hands and 120 seconds must pass since the last dismissal. For Duel, the room match must also be over. Practice and bonus games do not count as hands. The first interval starts after practice or when an existing player first enters the updated game. The app saves both counters across restarts. A missed or failed ad never resets them.

Use Poker → Build Android APK (test ads) or `BuildGame.Android` for device testing. It uses Google's sample units. Development builds and builds with `POKER_TEST_ADS` also use sample units. Poker → Build Android AAB (live ads) or `BuildGame.AndroidBundle` produces `Builds/PokerOffline5CardDraw.aab` with production units. Other non-development builds default to live units. Set SHOWDOWN_KEYSTORE_PROPERTIES to an external keystore.properties containing storeFile, storePassword, keyAlias and keyPassword. The bundle build now requires the upload key. Verify the Play version code in Assets/Editor/BuildGame.cs before distribution. iOS and desktop builds have no ad integration.

On a fresh test APK, check the three banner screens and verify that practice, settings and the table have no banner. Use `adb logcat -s PokerAds Unity` to inspect the test build's Ad check messages. Finish five hands quickly and confirm no ad appears before 120 seconds. Once both thresholds are met, finish a Duel, dismiss the ad and verify that the next action happens once. Restart and check that both thresholds still apply.

## Build and verify

Run from this directory with the Unity build modules for the desired targets installed. Change the editor path for other machines.

```sh
UNITY=/Applications/Unity/Hub/Editor/6000.3.25f1/Unity.app/Contents/MacOS/Unity
mkdir -p Builds
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod Checks.Run -logFile "$PWD/Builds/checks.log"
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget Android -executeMethod BuildGame.Android -logFile "$PWD/Builds/android.log"
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget iOS -executeMethod BuildGame.IOS -logFile "$PWD/Builds/ios-export.log"
"$UNITY" -batchmode -nographics -quit -projectPath "$PWD" -buildTarget OSXUniversal -executeMethod BuildGame.Mac -logFile "$PWD/Builds/mac.log"
```

For iOS, open `Builds/iOS/Unity-iPhone.xcodeproj` in Xcode, choose the Unity-iPhone scheme and the development team for the paired device, then build and run. The bundle ID is `com.micorlov.pokervsdealer`. Signing material stays outside the Unity source archive.

Checks cover all 12 bonus games across 6,000 hands, rotation and saved payouts, category counts over all 2,598,960 hands, 12,000 simulated rounds, 2,000 matched Duel and Solo hands with identical seeds, match persistence, rematches, rank hints, hold masks, split pots, persistence and daily rewards. The build outputs in `Builds/` are ignored by Git. The ARM64 APK uses the existing package ID and a local debug signature. It is for a separate test device or emulator and cannot update an install signed by Google Play. The Mac build is local. The build commands do not upload anything to Play Console.

## Art and sound

The dealer in the app icon, lobby and table was adapted from the owner's Video Poker reference in the poker folder on the external drive. The game uses original generated casino artwork, city panoramas and a title logo. The Sora fonts and Lucide icons have license texts in Licenses. Sound effects are bundled in `Assets/Resources/`. The original English voice clips, tutorial cues and modular result announcements were recorded with Sound and trimmed and leveled individually.

The reference review used the Play Console portfolio and local game sources. Omaha informed daily missions and a set bonus, Blackjack 21 the seven-day gift cycle, Video Poker the chip levels, and the trainer games the XP ladder and optional hold suggestion. Room trophies follow the per-stage goals used in the racing games. The personal collection records hand types. Table layout and visual hierarchy were informed by the public screenshots of Zynga Poker, WSOP and Pokerist. No competitor artwork is bundled.

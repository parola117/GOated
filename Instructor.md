# Instructor.md — BeachPleaseGo (Hackstage Hackathon)

> Context file for anyone (human or AI) joining the project. Read this first.
> Shared rules between teammates: **[CONTRACT.md](CONTRACT.md)** · Per-person plans: [PLAN_Coleg.md](PLAN_Coleg.md), [PLAN_Vlad.md](PLAN_Vlad.md)

## 1. The idea in one line

**BeachPleaseGo** is a mobile AR game for the **Beach, Please!** festival, with a Pokémon GO-style loop. Players hunt virtual versions of lineup artists, and **catching a secret artist reveals them as part of the lineup**.

- **Long-term vision:** city hunts (Bucharest, Constanța, Cluj) before the festival, Costinești during it, and year-round tour campaigns.
- **Hackathon scope:** **one indoor hall at Romexpo** with fixed spots. See section 3.
- **IP note:** Pokémon GO is the inspiration for the *genre* only. Don't use Pokémon names, art, sounds or UI in the build or the pitch.

## 2. Core mechanics (vision, summary of the Romanian doc)

| Mechanic | What it means |
|---|---|
| **AR artist hunt** | Artists appear as virtual avatars at spots. Players catch them to complete a collection. |
| **Guide mascot: Shelly** | Duolingo-style 2D mascot. Gives hints, reacts to events and hands out missions. |
| **Rewards & coins** | A catch gives XP and **Beach Coins** (shop: skins, merch, discounts). |
| **Viral loop via TikTok (#BeachPleaseGO)** | Players use the in-app AR filter, share to TikTok/Instagram and get Hype + XP. |
| **Live events** | Time-limited events (e.g. "Travis is on Main Stage NOW") with bonus XP and coins. |

### Why it fits Hackstage
- **01 Fans & Audience:** organic reach through TikTok sharing.
- **03 Brand Partnerships:** sponsor drops in the shop, plus an organizer dashboard (fan data).
- **04 Live & Festivals:** before (reveal hype), during (live events), after (collection).
- **Jackpot (Automated Content):** the filter and challenges produce UGC.

## 3. Hackathon scope (current decisions)

- **Platform:** Unity, **Android only**, ARCore. **Local storage** (JSON), no server. Leaderboard and community data are **faked**.
- **Location:** one hall at **Romexpo**, Travis Scott on the stage, found with Cloud Anchors; backup = tap the stage floor to place him (no posters).
- **First artist:** **Travis Scott**. Mascot: **Shelly**.
- **Free tools only.**
- **Team:** Vlad = AR / hunt · Coleg = capture, progression, UI, Shelly, share, sound, texts · Bianca = 3D model + 2D art.

## 4. Capture flow (Issue #1, resolved)

Artists aren't handed over: **a catch = a reveal**.

- **No rarity tiers.** Two kinds of artist only: **announced** (unlocked from the start, shown in the collection) and **secret** (found only through capture).
- **Flow:** silhouette → lyric round 1 → **voice** hint → lyric round 2 → **name** reveal (confetti, vibration) → rewards.
- **Complete-the-lyric mini-game:** a line from one of the artist's songs with a missing word, 4 options, 10 s. A round = 3 questions, 2 correct to pass. Fail = the artist leaves and comes back (Encore). Questions live in `Data/lyrics.json`.

Brainstorm outcome:
| Idea | Status |
|---|---|
| Complete the lyric | ✅ main mini-game (replaced the DJ crossfader) |
| Something with a beat (DJ crossfader) | ❌ replaced by the lyric quiz |
| Progressive reveal silhouette → voice → name | ✅ kept |
| Community progress bar + leaderboard | ✅ kept (faked data) |
| Genre mini-games (rap rhyme pick) | stretch |
| Co-op raid | stretch |
| Guess the artist | to consider |
| Hype meter (mic/shake), dance mirror, city scavenger hunts | ❌ cut |

## 5. Progression (mostly a façade for the demo)

| Resource | Role |
|---|---|
| **XP** | Moves you along the **Drumul spre Litoral** road (10 levels, Clash Royale-style) |
| **Beach Coins** | Shop currency: skins, merch, discounts, a sponsor drop |
| **Hype** | Multiplier x1 → x2. Grows with daily activity and TikTok shares (max 1/day), drops on inactive days |

- **Real logic:** capture → XP/coins/Hype saved locally, collection.
- **Façade** (hardcoded from `balance.json` + debug buttons): Drumul spre Litoral, shop, leaderboard, community bar, organizer dashboard.
- No real-money purchases (real prizes → pay-to-win and legal risk).
- Stretch: perks / crew of 3 caught artists.

## 6. Decisions log
- Unity chosen as engine (team experience).
- No rarity: announced vs. secret artists only, one capture flow for all.
- Hackathon runs in one Romexpo hall, not in cities.
- Android only, local JSON storage, faked online data.
- First artist Travis Scott, mascot Shelly.
- 3D model and 2D art handled by Bianca.
- Beach Road renamed to **Drumul spre Litoral**. Progression screens are a façade.
- Shared contract lives in CONTRACT.md only (not copied into plans).
- No tutorial: Shelly's onboarding explains the catch, the first real catch is Travis.
- Capture challenge = complete the lyrics of one of the artist's songs (replaces the DJ crossfader).
- Virtual autographs dropped: a catch gives XP and coins, the collection shows the portrait.

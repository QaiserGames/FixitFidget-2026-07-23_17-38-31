# Every regular has a card

*Round 5, 7 Nov 2026, Builder K ("The people"): the list. Round 6, 8 Nov 2026, Builder C ("People talk"): the cards, in the format
he approved on 7 Nov (his call 6), two of them written in full for his voice check.*

**Everything below is PLACEHOLDER COPY for his sister to rewrite.** The names come from the café's roster, and the drinks from the menu.
Her words replace these lines, and nothing else needs to change.

## Why this page exists

On 6 Nov (Day 2) he said: "They should not know anything about Grace. Every customer should be different… every NPC should have
like their own backstory. So it feels authentic… Malcolm always gets coffee." On 7 Nov, after playing 195d12f: "i have no idea why
i can talk to certain customers and they all just tell me about grace. remember this should feel real and natural, where every npc
actually is someone, and has a routine or a certain set of dialogue … the npcs and the overall world should feel alive, but it
doesnt." The page's answer, which he picked (call 6): a card per person, visible routines, talk to anyone RPG-style (look → name →
press → they speak), clues only from Walter (visiting in person) and the Officer, threads; two cards (Malcolm, Nina) written first.

The game's copy is the data in `Assets/Scripts/Regulars.cs` (one record per card). This page is the same cards in prose. **If a line
changes, change it in both places.** The check `Fixit Fidget › Checks › People's lines` reads the data and says if a line breaks a
rule. Grace's, the Officer's and Walter's greetings and reactions live on their profile assets (`Assets/Data/Regulars/Regular_*.asset`)
instead, where the game already reads a regular's lines; this page says which field.

## The card format

Per person: **Who** · **Carries** · **Drink** · **Table** · **Routine** · **Voice** (three words) · **Greetings** (first visit /
regular / after three visits) · **Small talk** (8) · **Reactions** (right drink, wrong drink, a long wait, a repair done well, done
badly) · **Thread** (3–5 beats across visits) · **Knows**.

## What the game does with a card today

- **Talk to anyone.** Look at a seated person, their name shows (pinned over them from above, under the crosshair in first person),
  press: "Talk to Malcolm". They look round at Ace and say a line in a bubble, as themselves. From above the person Ace faces wins
  the press; facing nobody, a chore in reach (a cup to clear, a device to set down) comes first. A seated customer waiting on a repair
  gets the same talk once nothing else is to be done for them. A guest with no name is dealt one when they sit (`Regulars.GuestNames*`),
  so nobody is "Customer".
- **What they say, in this order:** the clue they hold (Walter's, once: the notebook learns it); what's happening now where a line
  exists for it (a customer under the sweat drop says their card's long-wait line; the thread's beat for this visit, once a visit,
  when their visits are counted); their own small talk; their kind's (a laptop worker, one of a pair, their character, their mood);
  the shared eight. Never the same line twice in a day while another is left; not offered again while a line is up. Since run 1
  (8 Nov 2026: a shy stranger with one line said it three times in 6 s) everyone draws from at least three lines: their own, then
  their kind's, then the shared eight. A regular borrows only while their own hold fewer than three; a stranger always has the shared
  eight behind their kind's, so two strangers of one kind don't say the same line.
- **Greetings by visit count.** A profiled regular's three live in their asset (`lines` / `returnLines` / `warmLines`, the drink
  order), which the game already picks by how they've been treated. A name-only regular (Malcolm, Nina) orders in the card's greeting;
  their visits aren't counted until Round 4 gives them profiles, so until then it is the first visit's.
- **Reactions, only where the moment exists:** the right drink handed over, a repair handed back well or badly, a long wait (the
  storm-out, and the seated talk under the sweat drop). The wrong drink stays the shared "That's not my coffee." until that beat is in
  the pools: the card's line waits as data.
- **Threads** are data keyed by the visit (the Nth visit's beat), said on the first talk of a visit by a regular whose visits are
  counted. No markers, no objectives panel. **Routines** (Malcolm at 8:05, Omar's shutter at 8, Nina at 3:15) are Round 4's: here they
  are the card's words only.
- **Clues only from the people who'd know.** Walter visits in person on Day 2, mid-morning (`Fixit Fidget › NPC › The neighbour 1`
  makes his profile and his visit), orders his tea, sits, and says where Grace keeps her good cups when Ace talks to him. Nobody else
  ever mentions Grace, the Officer, the man, the bins, the cups or Walter (the check forbids those words in every card line). The
  Officer asks his own questions (`OfficerStory`); he answers none at a table.

---

## Malcolm — a full card

- **Who:** Drove the city's buses for thirty years. Retired. Wakes at five whether he wants to or not.
- **Carries:** The wind-up wristwatch from his retirement do. It stops when he forgets to wind it.
- **Drink:** Coffee, as it comes. Never says it; expects you to know by the third visit.
- **Table:** The stool nearest the till.
- **Routine:** Weekdays 8:05 to 8:40, the stool nearest the till, reads the paper, nods at Omar across the road. Saturdays never.
- **Voice:** Dry, brief, fond.
- **Greetings:**
  - First visit: "Morning. Coffee. However it comes."
  - Regular: "Morning. Coffee, like yesterday."
  - After three visits: "Morning. The usual." *(a statement, not a question; the ticket carries the coffee)*
- **Small talk (8):**
  1. "Thirty years of early buses. I still wake at five."
  2. "The 24 bus hated that hill. So did I."
  3. "Crossword's half done. The half I know."
  4. "Rain's coming off the water. Smell it?"
  5. "This stool's mine. Been mine since you opened."
  6. "Just the coffee. I know what I like."
  7. "Paper's all bad news. I read it anyway."
  8. "Retired, they said. Nobody told my alarm clock."
- **Reactions:**
  - Right drink: "That's the one. Knew you'd get there."
  - Wrong drink: "Nope. Coffee. The brown one."
  - A long wait: "Thirty years for a pension. I can wait for coffee."
  - A repair done well: "Ticking. Well, look at that."
  - Done badly: "Hm. It'll do till it doesn't."
- **Thread (4 beats):**
  1. Taps the watch: "Stopped again. I forgot to wind it. Don't start."
  2. He laughs it off: "Stopped again. Thirty years never late, and now this."
  3. Hands it over: "Look at the watch, if you've got a minute."
  4. After the repair: "My retirement do gave me that watch. Two speeches."
- **Knows:** The street, the Officer's break, nothing about Grace's kitchen.

## Nina — a full card

- **Who:** Teaches art at the school round the corner. Sketches whoever sits still long enough.
- **Carries:** A sketchbook, and a little speaker that only plays one song.
- **Drink:** Hot Chocolate, extra hot.
- **Table:** The window table, where the light is.
- **Routine:** Wednesdays 3:15 to 4:00, after school, the window table, sketching whoever sits still.
- **Voice:** Quick, warm, nosy.
- **Greetings:**
  - First visit: "Hi! Hot chocolate, please. Hot hot. Thirty eight-year-olds all day."
  - Regular: "Hot chocolate, extra hot. You remembered? You remembered."
  - After three visits: "The usual, Ace. Hot as you dare."
- **Small talk (8):**
  1. "I'm sketching everyone in here. Hold still a second."
  2. "Hot chocolate is a food group. I checked."
  3. "Thirty kids, one glue stick. Guess how that went."
  4. "Your hands are good to draw. Don't move them."
  5. "My speaker plays one song. It's a good song."
  6. "Wednesdays are mine. The kids get the other four."
  7. "The light's best at this table. Don't tell anyone."
  8. "Paint under my nails. It's a look."
- **Reactions:**
  - Right drink: "Oh, that's hot. That's perfect. Ow."
  - Wrong drink: "That's not hot chocolate. Nice try, though."
  - A long wait: "I've done three sketches of the counter. The counter's bored."
  - A repair done well: "It works! Hold still, you've earned a portrait."
  - Done badly: "Hm. The kids could've done that. Don't tell them."
- **Thread (4 beats):**
  1. "Speaker's stuck on one song. Week three. I love it."
  2. "Still one song. The kids know every word now."
  3. Hands it over: "Look at my speaker? Before the song finishes me."
  4. After the repair: "Speaker's fixed. I miss the song. Don't tell the kids."
- **Knows:** The school, the kids' parents, who sits where. Nothing about anyone's kitchen.

---

## The other seven — PLACEHOLDER cards

Each has K's two lines of small talk and the card's facts; every other field below marked PLACEHOLDER is for his sister. A
PLACEHOLDER field has no line in the game (the game says only what is written), so nobody hears a placeholder word.

### Grace
- **Who:** A retired school photographer on West Street: warm, exacting, widowed.
- **Carries:** The camera with her husband's scratched strap, which nobody is to change.
- **Drink:** Latte, no sugar.
- **Table:** The two-top by the window, facing the street.
- **Routine:** Mornings, after her walk; the reunion week brings her in twice (Days 1 and 2). PLACEHOLDER: Round 4 puts it on the clock.
- **Voice:** Warm, exacting, unhurried.
- **Greetings:** in `Regular_Grace.asset` (`lines`, `returnLines`, `warmLines`): hers already; PLACEHOLDER to revise.
- **Small talk (2 of 8):** "Six hundred school portraits every September. I still count heads." / "Everyone blinks in the first shot.
  Take the second one." PLACEHOLDER: six more.
- **Reactions:** in her asset (`drinkCompletedLines`, `passableRepairLines`, `rejectedRepairLines`, `stormedOut`). PLACEHOLDER to revise.
- **Thread:** her camera's two visits and the reunion photo are the game's story already (`GraceCameraEpisode`). PLACEHOLDER: a
  3–5 beat thread beyond it.
- **Knows:** Her own evening (she tells it herself on Day 2), the reunion. Nothing of the man.

### The Officer
- **Who:** Walks the beat round these blocks, by day and by night; notices everything, says little.
- **Carries:** A radio on his shoulder that crackles more than it talks.
- **Drink:** Coffee, black, first batch.
- **Table:** The window stool, where he can see the street.
- **Routine:** Past the window twice a day on the beat; in for the first batch mid-morning. PLACEHOLDER: Round 4.
- **Voice:** Dry, watchful, brief.
- **Greetings:** in `Regular_Officer.asset` (first visit "Coffee, black. That's all, Ace."; returning "Morning, Ace. Black. First
  batch."; trusted "Morning, Ace. The usual. First batch."). PLACEHOLDER to revise.
- **Small talk (2 of 8):** "First batch, always. The second tastes like overtime." / "Twenty years on these blocks. My knees remember
  every one." PLACEHOLDER: six more.
- **Reactions:** in his asset. PLACEHOLDER to revise.
- **Thread:** his questions are the night's story (`OfficerStory`). PLACEHOLDER beyond it.
- **Knows:** The street, who was out when. He asks his own questions; he answers none at a table.

### Walter
- **Who:** Grace's neighbour at 14 West Street; retired, grows roses, watches the street from his porch.
- **Carries:** A transistor radio for the ballgame, older than Ace.
- **Drink:** Tea, milk, two sugars.
- **Table:** A table by the window; he likes to see who goes by.
- **Routine:** Tuesdays mid-morning (Day 2, at .3 of the day), about a minute over his tea, then home to the porch. PLACEHOLDER: Round 4.
- **Voice:** Slow, warm, long-winded.
- **Greetings** (in `Regular_Walter.asset`, made by `The neighbour 1`):
  - First visit: "Tea, please. Milk, two sugars. I'm Walter, from West Street."
  - Regular: "Tea again, Ace. You know how I take it."
  - After three visits: "The usual, Ace. Milk, two sugars."
- **Small talk (3 of 8):** "My roses won a ribbon in 1989. I mention it." / "Ballgame's on at seven. Radio's older than you." /
  "Forty years on that porch. I know every car." PLACEHOLDER: five more.
- **Reactions** (in his asset): right drink "That's a proper cup. Thank you, Ace."; a long wait (storm-out) "I'll put my own kettle
  on. No harm done."; wrong drink, repairs: PLACEHOLDER (he brings no repair yet).
- **Thread (1 of 3–5):** "Radio only gets one station now. Luckily the right one." PLACEHOLDER: the radio, over visits.
- **Knows:** Where Grace keeps her good cups: his one clue, said once, as himself, seated: "Grace's good cups live in the kitchen
  cupboard. Top shelf." (the notebook: "Walter: good cups, kitchen cupboard, top shelf.", under Grace, overheard, likely). Nothing
  about the man.

### Priya
- **Who:** A night nurse at the hospital up the hill; comes in when her shift ends.
- **Carries:** A phone in a cracked case, full of her mother's voice notes.
- **Drink:** Tea, strong.
- **Table:** The quiet corner, back to the room.
- **Routine:** Off nights Tuesdays and Thursdays, in by eight, the corner seat, phone face down. PLACEHOLDER: Round 4.
- **Voice:** Tired, kind, funny.
- **Greetings:** PLACEHOLDER (first visit / regular / after three visits).
- **Small talk (2 of 8):** "Twelve-hour shift. My feet have filed a complaint." / "Tea after nights. Coffee would keep me up till
  Thursday." PLACEHOLDER: six more.
- **Reactions:** PLACEHOLDER (five).
- **Thread:** PLACEHOLDER (her mother's voice notes, over visits).
- **Knows:** The hospital, the night buses. Nothing of the street at night: she's at work.

### Valerie
- **Who:** Sells houses in the district; three phones, one espresso, no time.
- **Carries:** A key ring the size of a fist, and a tablet that won't hold a charge.
- **Drink:** Espresso, a single, standing up.
- **Table:** She doesn't sit. The end of the counter.
- **Routine:** Lunchtime weekdays, ten minutes door to door, on the phone both ways. PLACEHOLDER: Round 4.
- **Voice:** Fast, bright, clipped.
- **Greetings:** PLACEHOLDER.
- **Small talk (2 of 8):** "Showing at two. Smile, Valerie. Smile." / "One espresso, one decision. That's the job." PLACEHOLDER: six more.
- **Reactions:** PLACEHOLDER.
- **Thread:** PLACEHOLDER (the tablet, over visits).
- **Knows:** Every house on the block and what it sold for. Not who lives in them.

### Deshawn
- **Who:** Delivers food on a bike between classes; his phone is his boss.
- **Carries:** A bike helmet, and a phone mount held on with tape.
- **Drink:** Americano, large.
- **Table:** The stool by the door, helmet on the counter.
- **Routine:** Between deliveries, any hour; never more than ten minutes. PLACEHOLDER: Round 4.
- **Voice:** Quick, easy, out of breath.
- **Greetings:** PLACEHOLDER.
- **Small talk (2 of 8):** "Eleven deliveries before lunch. That hill hates me." / "When my phone dies, I'm fired till it charges."
  PLACEHOLDER: six more.
- **Reactions:** PLACEHOLDER.
- **Thread:** PLACEHOLDER (the phone mount, over visits).
- **Knows:** Every shortcut in the district. Nothing about anyone's house.

### Omar
- **Who:** Runs the hardware shop across the road; fixes everyone's things but his own.
- **Carries:** The shop's radio, held together with his own tape.
- **Drink:** Espresso, a double.
- **Table:** Standing at the counter; the shop opens at eight.
- **Routine:** 7:45 weekdays, a double at the counter; his shutter goes up at eight, seen through the window. PLACEHOLDER: Round 4.
- **Voice:** Gruff, practical, amused.
- **Greetings:** PLACEHOLDER.
- **Small talk (2 of 8):** "I sell hammers all day. Never touch one at home." / "Double espresso. Then I open the shop." PLACEHOLDER:
  six more.
- **Reactions:** PLACEHOLDER.
- **Thread:** PLACEHOLDER (the shop's radio, over visits).
- **Knows:** Who buys what across the road. Nothing about Grace's house.

---

## Everyone else at a table

A guest who isn't on the list is dealt a name when they sit (women: Carmen, Hana, Lucia, Marta, Noor, Sunny, Tess, Yolanda,
Dolores, Imani, June, Paloma; men: Arturo, Bram, Cyrus, Dev, Felix, Gus, Hector, Jonah, Lior, Mateo, Ravi, Teo; by the body's sex,
never a name already in the room; PLACEHOLDER) and gets a line by who they are today: a laptop worker, one of a pair, or their mood
(Relaxed, Hurried, Shy, Social, Distracted). A walk-in who stays for their drink gets a line by their character (Cheerful, Impatient,
Chatty, Rushed, Sentimental). These lines are in the same file (`Regulars.cs`, the kinds) and are placeholder copy too. E's eight
small-talk lines from Round 4 are the last resort. Six walk-in types with cards of their own are Round 4's.

## The rules every line keeps

The check holds every line to these rules:

- **One thing about the speaker.** No card line ever gives a fact for the night's notebook. It never names Grace, the Officer, the
  man, the bins, the cups, a bed, a film or Walter (the clue is the one exception, and only Walter says it).
- **Small talk: at most 10 words**, which is the bubble's budget, and about 90 characters.
- **Every other line aims for 90 characters and is never over 150.** Both full cards keep every line under 90. A line the bubble
  says at a table (a thread beat, the long wait) keeps the bubble's 10 words too.
- **One line per bubble.**
- **No line trails off in "...".** (8 Nov 2026: "Oh! Hi. I'm just... having a coffee." became "Oh! Hi. I'm just having a coffee."; his
  history with the "…" badge over guests. A pause can be a full stop.)

## What the game doesn't do yet

- Count a name-only regular's visits (so Malcolm's and Nina's greetings and threads advance): Round 4's profiles.
- Seat them at their table or bring them in on their routine: Round 4.
- Say the wrong-drink reaction in their own words (the shared "That's not my coffee." stands until the pools have the beat).
- Tell their story at the counter: his sister's words, for later.

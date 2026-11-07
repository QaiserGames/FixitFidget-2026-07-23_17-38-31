# Every regular has a story

*Round 5, 7 Nov 2026, Builder K ("The people"). His l3 pick a (6 Nov): "The list and placeholder lines in Round 6; her words later."*

**Everything below is PLACEHOLDER COPY for his sister to rewrite.** The names come from the café's roster, and the drinks from the menu.
The rest is a first draft so the game has something to say. Her words replace these lines, and nothing else needs to change.

## Why this list exists

On 6 Nov (Day 2) he said: "They should not know anything about Grace. Every customer should be different… every NPC should have
like their own backstory. So it feels authentic… Malcolm always gets coffee." The page's answer, which he picked, was: "The game needs a favourite
drink, a usual day and one thing they say about themselves per regular; your sister needs the same list to write from."

The game's copy is the data in `Assets/Scripts/Regulars.cs`. This page is the same list in prose. If a line changes, change it in
both places. The check `Fixit Fidget › Checks › People's lines` reads the data and says if a line breaks a rule.

## The regulars

One line each: who they are, what they want from Ace, and what they carry. Then their drink, their usual day, and what they say at
their table when Ace chats to them.

- **Grace** is a retired school photographer on West Street: warm, exacting, widowed. She wants her husband's camera to survive
  the family reunion, and, this once, to be in the picture herself. She carries the camera with her husband's scratched strap, which
  nobody is to change.
  *Latte, no sugar. Mondays and Tuesdays this week (the reunion), in the mornings.*
  Says: "Six hundred school portraits every September. I still count heads." / "Everyone blinks in the first shot. Take the second one."
- **The Officer** walks the beat round these blocks, by day and by night. He notices everything and says little. He wants his
  coffee from the first batch and five quiet minutes at the window. He carries a radio on his shoulder that crackles more than it
  talks.
  *Coffee, black, first batch. Every weekday, mid-morning, on his break.*
  Says: "First batch, always. The second tastes like overtime." / "Twenty years on these blocks. My knees remember every one."
- **Walter** is Grace's neighbour at 14 West Street. He is retired, grows roses, and watches the street from his porch. He wants
  somebody who listens to the end of his stories. He carries a transistor radio for the ballgame that is older than Ace.
  *Tea, milk, two sugars. Tuesdays.* He has no visits of his own yet, so the game only uses his one clue (E's, Round 4).
  Says: "My roses won a ribbon in 1989. I mention it."
- **Malcolm** drove the city's buses for thirty years and is the first through the door every morning. He wants the usual,
  without having to say it. He carries the wind-up wristwatch from his retirement do, which stops whenever he forgets to wind it.
  *Coffee, as it comes. Every morning, first in.* (His scene spells him "Malcom". The game treats both spellings as him.)
  Says: "Thirty years of early buses. I still wake at five." / "Just the coffee. I know what I like."
- **Priya** is a night nurse at the hospital up the hill and comes in when her shift ends. She wants a quiet corner and a phone
  that lasts a twelve-hour shift. She carries a phone in a cracked case, full of her mother's voice notes.
  *Tea, strong. After her night shifts: Tuesdays and Thursdays, early.*
  Says: "Twelve-hour shift. My feet have filed a complaint." / "Tea after nights. Coffee would keep me up till Thursday."
- **Valerie** sells houses in the district: three phones, one espresso, no time. She wants everything working before her two
  o'clock showing. She carries a key ring the size of a fist and a tablet that won't hold a charge.
  *Espresso, a single, standing up. Weekdays at lunch, in a hurry.*
  Says: "Showing at two. Smile, Valerie. Smile." / "One espresso, one decision. That's the job."
- **Deshawn** delivers food on a bike between classes, and his phone is his boss. He wants his phone back fast, because every
  minute offline is a delivery he doesn't get. He carries a bike helmet and a phone mount held on with tape.
  *Americano, large. Any day, between deliveries.*
  Says: "Eleven deliveries before lunch. That hill hates me." / "When my phone dies, I'm fired till it charges."
- **Nina** teaches art at the school round the corner and sketches whoever sits still. She wants a warm drink and a face to draw.
  She carries a sketchbook and a little speaker that only plays one song.
  *Hot Chocolate, extra hot. Wednesdays, after school.*
  Says: "I'm sketching everyone in here. Hold still a second." / "Hot chocolate is a food group. I checked."
- **Omar** runs the hardware shop across the road and fixes everyone's things but his own. He wants somebody else to fix his
  things, for once. He carries the shop's radio, held together with his own tape.
  *Espresso, a double. Every weekday, before he opens at eight.*
  Says: "I sell hammers all day. Never touch one at home." / "Double espresso. Then I open the shop."

## Everyone else at a table

A guest who isn't on the list gets a line by who they are today: a laptop worker, one of a pair, or their mood (Relaxed, Hurried,
Shy, Social, Distracted). A walk-in who stays for their drink gets a line by their character (Cheerful, Impatient, Chatty, Rushed,
Sentimental). These lines are in the same file (`Regulars.cs`, the kinds) and are placeholder copy too. E's eight small-talk lines
from Round 4 are the last resort. The day's clue lines stay where E put them: with Grace, her neighbour and the man.

## The rules every line keeps

The check holds every line to these rules:

- **One thing about the speaker.** Small talk never gives a fact for the night's notebook. It never names Grace, the Officer, the
  man, the bins, the cups, a bed, a film or Walter.
- **At most 10 words**, which is the bubble's budget.
- **About 90 characters at most, and never over 150.** The plate shows a 150-character line whole, but a table chat is short.

## What the game does with it today, and what it doesn't yet

- **Does:** press E on any seated guest and they say one of their lines, once per visit. A line not yet said that day comes
  first. A regular is recognised by their profile or their name and says their own lines.
- **Doesn't yet:**
  - Order their favourite drink. Walk-ins' drinks are rolled in `CustomerSpawner`, which is Builder T's file. The request is in
    Round 5 K's report.
  - Come in on their usual day.
  - Tell their story at the counter. Those are his sister's words, for later.

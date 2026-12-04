# Music

The Music page plays the game's songs, changes the instruments a song uses, swaps songs in and out as files or MIDI, and edits the notes themselves in a piano roll.

![The Music page with song 00 selected](images/l1-music.png)

## How the page is laid out

- The **Song list** on the left has the game's 37 song slots (`00`-`24`), named after the name the game keeps inside each song (World map, Town, Battle, Boss 2...).
- The right side has four tabs: **Song** (listen, instruments, files), **Songs from other games** (fan arrangements to put in your game), **Radio** (songs one after another) and **Notes** (the note editor).
- Edits are saved by themselves: see "How your edits are saved" on the [Characters](l1-characters) page.

Which song a map or event plays is set on the [Events](l1-events) page (command `0A`). This page changes what a song slot sounds like, everywhere the game plays it.

## Song tab

### Listen

- **Play** plays the song with the game's own sound driver on an emulated sound chip. **Stop** stops it.
- **Save as WAV...** records 90 seconds of it to a WAV file.
- The line under the buttons gives the song's internal name and its size, out of the 6,144 bytes the sound driver has room for.

### Instruments this song loads

The box lists the instruments the song loads, as hex numbers. Each song plays its notes with the instruments in this list, in order, so swapping one for another changes how the song sounds (for example a different lead).

- Up to 8 numbers, each `10`-`37`.
- Instruments `00`-`0F` and `30`-`3F` are always there.
- They are written when you pick another song or save; then **Play** to hear them.

### Custom music

- **Export song...** saves the song as a `.lfsong` file: the song exactly as the game stores it.
- **Import song...** puts a `.lfsong` file into the selected slot, after asking. Everywhere the game plays that song, it now plays the new one (for example a different battle song, or a song someone else shared).

### MIDI

- **Export MIDI...** saves the song as a MIDI file: each of the 8 game channels is one track and plays one note at a time; program numbers are the game's instrument numbers.
- **Import MIDI...** reads a MIDI file into the selected slot, after asking. The status line lists anything that didn't come through (an instrument the song can't load, for example).

> Tip: Keep the `loopStart` and `loopEnd` markers to say where the song repeats; without them the whole song repeats. Lufia-only settings (echo, tuning, ties) travel as `lufia:` text events: leave them in place.

If a song grows too big for its old space, Lufia Forge asks to expand the ROM to 2 MB.

## Songs from other games tab

637 fan arrangements of other games' music come with Lufia Forge (the same songs Lufia II's [Randomizer](l2-randomizer) uses). Any of them can go into your game in place of one of its songs.

1. Pick the song to replace in the **Song list** on the left.
2. Type in **Search** to find a song by its title, game, composer or arranger, and pick it. The line under the list names its game, composer and arranger.
3. **Listen** plays it the way it would sound in the game, with Lufia's own instruments on the game's sound driver. Nothing is written yet. **Stop** stops it.
4. **Put it in the song picked** replaces the song after asking. The song is played through on the game's sound driver first, so one that would stop the music isn't written. Edit > Undo takes it back.

Each song's instruments become the nearest ones Lufia has (up to 8 loaded ones, like the game's songs), its drums go on drum channels, and every channel repeats in step.

> Note: A song from the library can be at most 4,094 bytes: a bigger one would write over the world map's encounter areas in the game, so the quietest channels are left out until it fits. The victory fanfare (song `1F`) only has room for a song's first bars, so only those go in, repeating.

> Tip: The songs are fans' arrangements of other games' music. Credit the arranger (named under the list) when you share your hack, and share it only as a patch. See `LICENSE-HACKS.md` (in Lufia Forge's folder).

## Radio tab

The Radio tab plays songs one after another, like a radio, on the game's own sound driver. Each song plays its start and its loop twice (between 40 seconds and 3 minutes), then fades into the next.

- **This game's songs** plays the songs of the game you're working on (as your project has them now). Silent slots and jingles of a few seconds are left out.
- **Songs from other games** plays the fan arrangements from the **Songs from other games** tab: the ones its search finds, or all 637 when the search is empty (type a game's name there for a station of that game's songs).
- **Shuffle** plays them in a random order. Switching it while a song plays keeps that song going and mixes (or sorts) the rest.
- **Play radio** starts it, **Back** and **Next** skip, **Stop** stops it. **NOW PLAYING** shows the song, its game and arranger, how long it plays and what's up next.
- **PLAYLIST** lists the station's songs in the order they play, before you start it too. Click any song to play it (this starts the radio if it's off); the radio goes on from there. The song playing is highlighted.
- **Pop out** puts the radio in a window of its own, so you can keep it next to whatever page you work on. **Put back** (or closing that window) brings it back to the tab. The window remembers where you put it.

The radio keeps playing while you work on other pages. Playing anything else (a song on the Song tab, Listen, a sound) stops it.

## Notes tab

The Notes tab is a piano roll for the selected song. Lufia II's Music page uses the same editor.

![The Notes tab of the Music page, with the piano roll and the note inspector](images/l1-music-notes.png)

### Channels and the toolbar

- **Channel** picks one of the 8 channels (an empty one says `(empty)`). **Drums** makes it a drum channel: each note then picks a drum sound instead of a pitch.
- **Play** plays the edited song from the start, **From cursor** from the blue cursor (Space), **Stop** stops.
- **Snap**: the steps notes start, move and stretch in. **New note**: the length of a clicked note. **Velocity**: the loudness of new notes, 1-127.
- **Tempo**: the game's tempo number, 1-255 (a tick lasts tempo x 125 microseconds, so smaller is faster). The BPM shows next to it.
- **Undo** and **Redo** (Ctrl+Z, Ctrl+Y) step through your note edits. **Reload** throws your note changes away and reads the song from the project again.
- The size of the edited song shows at the end of the toolbar.

### Using the piano roll

- Click to make a note (drag right to make it longer). Drag a note to move it, drag its right edge to resize it. Right-click deletes.
- Shift+drag selects a box of notes; Ctrl+click adds a note to the selection.
- Click the ruler to move the cursor. Drag the green and red flags to move the loop.
- Arrows move the selection, Delete deletes, Ctrl+C and Ctrl+V copy and paste.
- The mouse wheel scrolls (Shift = sideways, Ctrl = zoom). Click a piano key to hear it.

### Note inspector

- **SELECTED NOTES**: **Pitch** (C4, F#5... or a number, 60 = C4), **Start** (bar.beat.tick, 48 ticks a beat), **Length** (1-255 ticks, 48 = a quarter note) and **Velocity**. With several notes selected, a blank field means they differ; typing sets them all. The buttons move notes a semitone or an octave, **Quantize** puts them on the snap grid, and **Copy**, **Paste** (at the cursor, into this channel) and **Delete** do what they say.
- **INSTRUMENT, VOLUME, PAN**: the channel's events. Pick a **Kind** (Instrument hex 00-3F, Volume 0-127, Pan 0-127 with 64 centre), a **Value** and **When**, then **Add at cursor**, **Update** or **Remove**. The channel plays with the last instrument set before each note. Instruments `10`-`2F` are added to the song's load list when it is written.
- **LOOP**: says where the song repeats. **Loop from cursor** and **Jump back at cursor** set the loop; **Stop at cursor** makes the song end there instead of repeating. **Same loop for every channel** keeps the channels together.
- **Hear notes when clicked** and **Follow the playhead** do what they say.

The notes are written to the project like any other edit: when you pick another song, change page, save, or click **Apply** in the top bar. Notes that start after the loop end or song end are left out, and the status line says how many.

# Music (Lufia II)

The Music page lists Lufia II's songs. You can listen to them as the game plays them, save them as WAV, export and import them as MIDI, and change their notes on a piano roll.

![The Music page with the first song selected](images/l2-music.png)

## The song list

The **Song list** on the left shows the songs `00` to `3E` by number (hex) and name. Pick one and the right side shows it on four tabs: **Song**, **Songs from other games**, **Radio** and **Notes**.

Which song a map plays is not set here: the map's events do it, with the "Set the map's music" command (usually in the map's start-up script), and a cutscene can play a song for a moment with "Play a song now". See [Events](l2-events).

## Song tab

### LISTEN

- **Play** plays the song with the game's own sound driver on an emulated sound chip, so it sounds as in the game. **Stop** stops it.
- **Save as WAV...** saves 90 seconds of the song as the game sounds.

### MIDI

- **Export MIDI...** saves the song as a MIDI file, one track per channel. Each instrument gets a General MIDI program near its sample, drums go on MIDI channel 10, and the loop is marked. A MIDI player only gives an idea of the song, as MIDI can't hold the game's own instruments; Save as WAV keeps the real sound.
- **Import MIDI...** puts a MIDI file in place of the song shown. Lufia Forge tells you how big it is and lists any warnings, and asks before it replaces the song. It is written at once (Edit > Undo takes it back), and the ROM grows if the song needs more room.

### SONG

Facts about the song: its internal name, its size out of the 5,120 bytes the sound driver has room for, its tempo, how many channels play notes (and how many are drums), the samples it loads of its own, and whether it repeats forever or plays once.

> Note: A song can be at most 5,120 bytes. A MIDI import or note edit that makes it bigger can't be written.

## Songs from other games tab

637 fan arrangements of other games' music come with Lufia Forge (the same songs the [Randomizer](l2-randomizer)'s **Songs from other games** uses). Any of them can go into your game in place of one of its songs.

1. Pick the song to replace in the **Song list** on the left.
2. Type in **Search** to find a song by its title, game, composer or arranger, and pick it. The line under the list names its game, composer and arranger.
3. **Listen** plays it the way it would sound in that song, with Lufia II's own instruments on the game's sound driver. Nothing is written yet. **Stop** stops it.
4. **Put it in the song picked** replaces the song after asking. The song is played through on the game's sound driver first, so one that would stop the music isn't written. Edit > Undo takes it back.

With **Show its name when it starts** ticked, the song's name and game show at the top of the screen for 3 seconds when it starts in a town or dungeon (not in battles or on the world map).

> Note: The victory fanfare (song `1D`) only has room for a song's first bars, so only those go in, repeating. A song bigger than about 4 KB, even with its quietest channels left out, can't go in: it would write over the screen's text in the game.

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

The Notes tab is a piano roll of the song, the same one Lufia 1's music editor has.

![The Notes tab: the song on a piano roll](images/l2-music-notes.png)

- **Channel**: pick the channel to edit. **Drums** makes it a drum channel, where each note picks a drum sound instead of a pitch.
- **Play** plays the edited song from the start, **From cursor** from the blue cursor (Space), **Stop** stops.
- **Snap**, **New note** (the length of a clicked note), **Velocity** (loudness of new notes, 1-127) and **Tempo** (the game's tempo number, 1-255: smaller is faster).
- **Undo**, **Redo** and **Reload** (throw away the changes and read the song from the ROM again).
- **SELECTED NOTES**: **Pitch**, **Start**, **Length** and **Velocity** of the picked notes, the up and down buttons (a semitone or an octave), **Quantize**, **Copy**, **Paste** and **Delete**.
- **INSTRUMENT, VOLUME, PAN**: the channel's instrument, volume and pan changes, with **Add at cursor**, **Update** and **Remove**. The channel plays each note with the last instrument set before it.
- **LOOP**: **Loop from cursor**, **Jump back at cursor**, **Stop at cursor** (the song ends there instead of repeating) and **Same loop for every channel**.
- **Hear notes when clicked** and **Follow the playhead**.

On the roll: click to add a note (drag right to make it longer), drag a note to move it or its right edge to resize it, right-click to delete. Shift + drag selects a box, Ctrl + click adds to the selection. Click the ruler to move the cursor and drag the green and red flags to move the loop. The mouse wheel scrolls (Shift sideways, Ctrl zooms). Click a piano key to hear it.

Edited notes are written to the ROM when you pick another song, switch to another page or save the project. If they can't be written (the song got too big), they stay in the note editor on their own song so you can make it fit, or **Reload** to drop them.

The status line under the tabs says what happened last.

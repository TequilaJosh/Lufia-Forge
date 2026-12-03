; Lufia II (US): a song's name on screen for 3 seconds when it starts (the randomizer's "Songs from other games").
; the names are in Titles at the end of the block (Core/Lufia2/L2SongBanner.cs fills them): 64 songs x 32 bytes,
; byte 0 = how many letters (0 = no banner, the game's own songs), then the letters (ASCII, up to 30).
; how it shows: the letters go into the game's BG3 tilemap buffer ($7E:3000, the text layer: field, world map and
; battle keep it there, $80:87FC sends it to vram word $0800 when $74 has bit 2 or 3) and straight into vram, on row 1
; (in a battle row 19: its windows take the top), in the font the game
; keeps on BG3 (tile = ASCII), palette 0 with priority (like the game's battle messages, $2000). only on an empty
; row, only after 40 frames in a row at full brightness (so a battle's song waits for the battle screen), and when
; it goes, only the tiles still holding our letters are cleared (a text box drawn over them stays).
; the song number: $54 when the song file is unpacked ($80:941A sets it before the unpack, "S2" checked)
; HOOK = where the added code goes (any bank: reached by JML/JSL)

STATE  = $7FFEC0         ; 0 nothing, 1 waiting to show, 2 shown
SONG   = $7FFEC1         ; the song waiting
DRAWN  = $7FFEC2         ; 1 = our letters are in the buffer
CLEAR  = $7FFEC3         ; 1 = take them away first (a new song came)
SHOWN  = $7FFEC4         ; the song whose letters are in the buffer
COL    = $7FFEC6         ; word: where the letters start in the row (bytes)
LEN    = $7FFEC8         ; word: how many letters
TIMER  = $7FFECA         ; word: frames left on show
WAIT   = $7FFECC         ; word: frames waited to show
SRC    = $7FFECE         ; word
DST    = $7FFED0         ; word
CNT    = $7FFED2         ; word
STEADY = $7FFED4         ; word: frames in a row at full brightness
ROWOFS = $7FFED6         ; word: the row's place in the buffer (row x 64)
LAST   = $7FFEDA         ; the last song shown + 1 (0 none): the map's song again after a battle doesn't show again
INBUF  = $7FFED8         ; word: 1 = the letters go in the buffer too (field), 0 = vram only (a battle moves its
                         ; buffer's lines about when its text scrolls, ours would go along)
BUF    = $7E3000         ; the BG3 buffer

; ================= every frame: the nmi's first jump (A/X/Y 16-bit and pushed; DB and D are the interrupted code's)
org $808634
  jml NmiHook            ; was JML $808638

; ================= the song is unpacked and checked: A 8-bit, X 16-bit, DB $80
org $80944E
  jsl SongLoaded         ; was LDA $7E203A (the song's own-samples byte; the BEQ after it goes by it)

org HOOK
SongLoaded:
  php
  sep #$20
  rep #$10
  phx
  lda $000054
  cmp #$40
  bcs SongDone
  rep #$20
  and #$00FF
  asl A
  asl A
  asl A
  asl A
  asl A
  tax
  sep #$20
  lda Titles,x
  beq SongNoTitle
  lda $000054
  inc A
  cmp LAST
  beq SongNoTitle
  lda $000054
  sta SONG
  lda DRAWN
  sta CLEAR
  lda #$01
  sta STATE
  lda #$00
  sta WAIT
  sta WAIT+1
  sta STEADY
  sta STEADY+1
  bra SongDone
SongNoTitle:
  ; a song of the game's own: a banner still waiting goes (one on show takes itself away in time)
  lda STATE
  cmp #$01
  bne SongDone
  lda #$00
  sta STATE
SongDone:
  plx
  plp
  lda $7E203A
  rtl

NmiHook:
  sep #$20
  rep #$10
  lda STATE
  ora CLEAR
  bne NmiBusy
  jml $808638            ; (nothing to do: most frames)
NmiBusy:
  lda CLEAR
  bne NmiTakeAway
  lda STATE
  cmp #$02
  bne NmiWaiting
  rep #$20
  lda TIMER
  beq NmiTimeUp
  dec A
  sta TIMER
  ; a battle writes its own text layer over ours now and then: ours again, while the screen is on
  lda INBUF
  sep #$20
  bne NmiLeave
  lda $000583
  cmp #$0F
  bne NmiLeave
  jsl PutLetters
  bra NmiLeave
NmiTimeUp:
  sep #$20
  lda #$00
  sta STATE
NmiTakeAway:
  lda #$00
  sta CLEAR
  lda DRAWN
  beq NmiWaiting
  lda #$00
  sta DRAWN
  jsl TakeAway
NmiWaiting:
  lda STATE
  cmp #$01
  bne NmiLeave
  rep #$20
  lda WAIT
  inc A
  sta WAIT
  cmp #$0384             ; 15 seconds: give up
  sep #$20
  bcc NmiTry
  lda #$00
  sta STATE
  bra NmiLeave
NmiLeave:
  jml $808638
NmiTry:
  ; not on the world map (maps 00 and 01: their vram at word $0800 is the map's own, no text layer): it waits there
  ; and goes when the screen is on (the song is the world map's)
  lda $0005AC
  cmp #$02
  bcs NmiNotWorld
  lda $000583
  cmp #$0F
  bne NmiWait
  lda #$00
  sta STATE
NmiWait:
  lda #$00
  sta STEADY
  sta STEADY+1
  jml $808638
NmiNotWorld:
  ; not in a battle ($71 0: it sends vram by its own queue and its windows move about)
  lda $000071
  beq NmiWait
  ; full brightness, 40 frames in a row (the game isn't writing vram itself then: the screen is on)
  lda $000583
  cmp #$0F
  bne NmiWait
  rep #$20
  lda STEADY
  inc A
  sta STEADY
  cmp #$0028
  sep #$20
  bcc NmiOut
  ; the row: 1 at the top, in a battle 19 ($71 0 there: it sends vram by its own queue, its windows take the top)
  rep #$20
  lda #$0040
  sta ROWOFS
  lda #$0001
  sta INBUF
  sep #$20
  lda $000071
  bne NmiRowSet
  rep #$20
  lda #$04C0
  sta ROWOFS
  lda #$0000
  sta INBUF
NmiRowSet:
  ; it has to be empty
  rep #$20
  lda ROWOFS
  clc
  adc #$003E
  tax
  lda #$0020
  sta CNT
NmiBlank:
  lda BUF,x
  bne NmiRowBusy
  dex
  dex
  lda CNT
  dec A
  sta CNT
  bne NmiBlank
  sep #$20
  jsl Draw
  bra NmiOut
NmiRowBusy:
  sep #$20
  bra NmiOut
NmiNotSteady:
  lda #$00
  sta STEADY
  sta STEADY+1
NmiOut:
  jml $808638

; the letters of SONG into the row, centred (A/X 16-bit inside)
Draw:
  rep #$30
  lda SONG
  and #$00FF
  asl A
  asl A
  asl A
  asl A
  asl A
  sta SRC
  tax
  lda Titles,x
  and #$00FF
  cmp #$001F
  bcc DrawLen
  lda #$001E
DrawLen:
  sta LEN
  sta CNT
  bne DrawGo
  sep #$20
  rtl
DrawGo:
  lda #$0020
  sec
  sbc LEN
  lsr A
  asl A
  sta COL
  clc
  adc ROWOFS
  sta DST
  ; straight into vram too (the map at word $0800): the battle sends its buffer by its own queue, the field only when
  ; $74 asks
  sep #$20
  lda #$80
  sta $002115
  rep #$20
  lda DST
  lsr A
  clc
  adc #$0800
  sta $002116
DrawLoop:
  lda SRC
  inc A
  sta SRC
  tax
  lda Titles,x
  and #$00FF
  ora #$2000
  sta $002118            ; (the address steps itself)
  pha
  lda DST
  tax
  lda INBUF
  beq DrawNoBuf
  pla
  sta BUF,x
  bra DrawNext
DrawNoBuf:
  pla
DrawNext:
  inx
  inx
  txa
  sta DST
  lda CNT
  dec A
  sta CNT
  bne DrawLoop
  lda #$00B4             ; 3 seconds
  sta TIMER
  sep #$20
  lda SONG
  sta SHOWN
  inc A
  sta LAST
  lda #$01
  sta DRAWN
  lda #$02
  sta STATE
  jsl AskUpload
DrawDone:
  sep #$20
  rtl

; SHOWN's letters into vram again (A/X 16-bit inside)
PutLetters:
  rep #$30
  lda SHOWN
  and #$00FF
  asl A
  asl A
  asl A
  asl A
  asl A
  sta SRC
  sep #$20
  lda #$80
  sta $002115
  rep #$20
  lda COL
  clc
  adc ROWOFS
  lsr A
  clc
  adc #$0800
  sta $002116
  lda LEN
  sta CNT
  beq PutDone
PutLoop:
  lda SRC
  inc A
  sta SRC
  tax
  lda Titles,x
  and #$00FF
  ora #$2000
  sta $002118
  lda CNT
  dec A
  sta CNT
  bne PutLoop
PutDone:
  sep #$20
  rtl

; the tiles of SHOWN's letters that are still ours go back to empty
TakeAway:
  rep #$30
  lda SHOWN
  and #$00FF
  asl A
  asl A
  asl A
  asl A
  asl A
  sta SRC
  lda COL
  clc
  adc ROWOFS
  sta DST
  lda LEN
  sta CNT
  beq TakeDone
TakeLoop:
  lda SRC
  inc A
  sta SRC
  tax
  lda Titles,x
  and #$00FF
  ora #$2000
  pha
  lda DST
  tax
  lda INBUF
  beq TakeNoBuf
  ; (field) out of the buffer, where it's still ours
  pla
  cmp BUF,x
  bne TakeVram
  lda #$0000
  sta BUF,x
  bra TakeVram
TakeNoBuf:
  pla
TakeVram:
  ; vram gets what the buffer has there, while the screen is on (with it off the game may be writing vram itself)
  sep #$20
  lda $000583
  cmp #$0F
  rep #$20
  bne TakeSkip
  sep #$20
  lda #$80
  sta $002115
  rep #$20
  txa
  lsr A
  clc
  adc #$0800
  sta $002116
  lda BUF,x
  sta $002118
TakeSkip:
  inx
  inx
  txa
  sta DST
  lda CNT
  dec A
  sta CNT
  bne TakeLoop
  sep #$20
  jsl AskUpload
TakeDone:
  sep #$20
  rtl

; the field sends its BG3 buffer when $74 asks (bits 2-3) and $71 lets the nmi send vram. not in a battle ($71 0):
; a bit left set there would send the battle's buffer to the field after it
AskUpload:
  sep #$20
  lda $000071
  beq AskDone
  lda $000074
  ora #$0C
  sta $000074
AskDone:
  rtl

Titles:

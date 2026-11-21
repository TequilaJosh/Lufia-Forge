; Lufia II (US): a mini map in a corner of the world map (Start shows or hides it) and a full-screen map (Select) with
; the party's place blinking on it. the pictures are lufia forge's: a 32 KB region per world (see Core/Lufia2/L2MapScreens.cs),
; found through Dir, the 64 bytes right after this code:
;   +0 count of worlds with pictures (world n = counter 0F, lufia forge's more worlds; 0 = lufia 2's)
;   +1 mini map x, +2 mini map y (top left, screen pixels)
;   +4 long: place names (only lufia forge reads them)
;   +8 per world, 6 bytes: long region, word size of the full map's tiles in bytes
; a region: +0000 mini map tiles (sprite table 1 rows 0-7, 4 KB: the map as 4 32x32 sprites at 00 04 40 44, the
; party's dot at 08), +1000 its colours (sprite palette 3), +1020 the full map's colours, +1040 the full map
; (32 x 28 tilemap), +1800 the full map's tiles
; HOOK = where the added code goes (any bank: everything is reached by JSL)

MAPFLAG = $7FFEF0
MINIOFF = $7FFEF1
PREV    = $7FFEF2
WORLD   = $7FFEF3
BLINK   = $7FFEF4
MX      = $7FFEF5
MY      = $7FFEF6
TMP     = $7FFEF7

; ================= the world map loop's menu check (on each tile centre): Select there opens the full map instead
org $869ADB
  jsl MapCheck           ; was LDA $46 / BIT #$40 (X held: the menu). the BEQ after it stays
org $869B02
  jsl MenuOrMap          ; was JSL $829A4E (the field menu)

; ================= world map set-up, screen off: the mini map's tiles and colours
org $86CD61
  jsl MiniUpload         ; was LDA #$81 / STA $4200
  nop

; ================= every frame's sprites: the mini map after the game clears its sprites
org $86E1BC
  jsl MiniOam            ; was JSR $E640 (free the vram slots) / REP #$20
  nop

org HOOK
; A 8-bit, X/Y 16-bit, DB = $86. Z clear = go on to the menu's code
MapCheck:
  lda #$00
  sta MAPFLAG
  lda $7E0047
  and #$20
  beq MapCheckMenu
  lda $7E09E1            ; on a ship that's moving: no menu, no map (the menu's own rule)
  beq MapCheckShip
  lda $7E09E0
  bne MapCheckMenu
MapCheckShip:
  jsl PickWorld
  bcs MapCheckMenu
  lda #$01
  sta MAPFLAG
  rtl
MapCheckMenu:
  lda $7E0046
  bit #$40
  rtl

; the menu's call: the full map when Select picked it
MenuOrMap:
  lda MAPFLAG
  beq MenuGo
  jml FullMap
MenuGo:
  jml $829A4E

; C clear: WORLD = the world on show, it has pictures. C set: none (the sea floor, the scenes, no pictures)
PickWorld:
  lda $7E09EA
  bne PickNone
  lda $7E07AD
  cmp Dir
  bcc PickHave
  lda #$00
PickHave:
  cmp Dir
  bcs PickNone
  sta WORLD
  clc
  rtl
PickNone:
  sec
  rtl

; X = WORLD x 6 (A 8-bit)
WorldX:
  lda WORLD
  asl A
  sta TMP
  asl A
  clc
  adc TMP
  rep #$20
  and #$00FF
  tax
  sep #$20
  rtl

; ================= set-up (screen off, nmi off): tiles to vram $5000, colours to palette 3 and its buffer place
MiniUpload:
  jsl PickWorld
  bcc MiniUpGo
  lda #$81
  sta $004200
  rtl
MiniUpGo:
  jsl WorldX
  lda #$80
  sta $002115
  rep #$20
  lda #$5000
  sta $002116
  lda Dir+8,x
  sta $004372
  lda #$1000
  sta $004375
  sep #$20
  lda Dir+10,x
  sta $004374
  lda #$01
  sta $004370
  lda #$18
  sta $004371
  lda #$80
  sta $00420B
  ; colours: straight into cgram (176 = sprite palette 3)
  lda #$B0
  sta $002121
  rep #$20
  lda Dir+8,x
  clc
  adc #$1000
  sta $004372
  lda #$0020
  sta $004375
  sep #$20
  lda #$00
  sta $004370
  lda #$22
  sta $004371
  lda #$80
  sta $00420B
  ; and into the colour buffer ($7E:0320 + 176 x 2), so uploads and fades keep them
  rep #$20
  lda #$0480
  sta $002181
  lda Dir+8,x
  clc
  adc #$1000
  sta $004372
  lda #$0020
  sta $004375
  sep #$20
  lda #$00
  sta $002183
  lda #$80
  sta $004371
  lda #$80
  sta $00420B
MiniUpDone:
  lda #$81
  sta $004200
  rtl

; ================= the sprites (A 8-bit; the game's are cleared, it adds its own from sprite 0 up after this)
MiniOam:
  rep #$20
  lda #$0000
  ldx #$003E
MiniFree:
  sta $7E12E5,x          ; what the replaced JSR did: the 32 vram slots unused for this frame
  dex
  dex
  bpl MiniFree
  sep #$20
  jsl MiniDraw
  rep #$20
  rtl

MiniDraw:
  ; Start (a new press) shows / hides it
  lda $7E0047
  and #$10
  sta TMP
  lda PREV
  eor #$FF
  and TMP
  beq MiniKeep
  lda MINIOFF
  cmp #$A5
  beq MiniTurnOn
  lda #$A5
  bra MiniTurn
MiniTurnOn:
  lda #$00
MiniTurn:
  sta MINIOFF
MiniKeep:
  lda TMP
  sta PREV
  lda MINIOFF
  cmp #$A5
  beq MiniOut
  lda $7E11DE            ; a scene runs
  bmi MiniOut
  jsl PickWorld
  bcc MiniShow
MiniOut:
  rtl
MiniShow:
  ; the map: sprites 124-127, 32 x 32, table 1 tiles 00 04 40 44, priority 3, palette 3
  lda Dir+1
  sta $7E02F0
  sta $7E02F8
  clc
  adc #$20
  sta $7E02F4
  sta $7E02FC
  lda Dir+2
  sta $7E02F1
  sta $7E02F5
  clc
  adc #$20
  sta $7E02F9
  sta $7E02FD
  lda #$00
  sta $7E02F2
  lda #$04
  sta $7E02F6
  lda #$40
  sta $7E02FA
  lda #$44
  sta $7E02FE
  lda #$37
  sta $7E02F3
  sta $7E02F7
  sta $7E02FB
  sta $7E02FF
  lda #$AA
  sta $7E031F
  ; the party's dot: sprite 123, 16 x 16 at tile 08 (its middle at 7, 7), off for 8 of every 32 frames
  lda $7E0040
  and #$18
  cmp #$18
  beq MiniNone
  rep #$20
  lda $7E11E8
  lsr A
  lsr A
  lsr A
  lsr A
  lsr A
  lsr A
  sep #$20
  clc
  adc Dir+1
  sec
  sbc #$07
  sta $7E02EC
  rep #$20
  lda $7E11EA
  lsr A
  lsr A
  lsr A
  lsr A
  lsr A
  lsr A
  sep #$20
  clc
  adc Dir+2
  sec
  sbc #$08
  sta $7E02ED
  lda #$08
  sta $7E02EE
  lda #$37
  sta $7E02EF
  lda $7E031E
  and #$3F
  sta $7E031E
MiniNone:
  rtl

; ================= the full map. the menu's path got here: faded out, screen off, the ship parked, the party's tile
; at $11F2 / $11F4. our own loop with nmi off; the game redraws the world map after, like after the menu
FullMap:
  lda #$00
  sta MAPFLAG
  jsl PickWorld
  bcc FullHave
  rtl
FullHave:
  jsl WorldX
  php
  phb
  lda #$80
  pha
  plb
  stz $4200
  lda #$80
  sta $2100
  stz $420C
  ; mode 1, bg 1 only: map at $3800, tiles at 0. sprites 8 x 8 at $6000
  lda #$01
  sta $2105
  lda #$38
  sta $2107
  stz $210B
  stz $210D
  stz $210D
  lda #$FF
  sta $210E
  lda #$03
  sta $210E
  lda #$11
  sta $212C
  stz $212D
  stz $2130
  stz $2131
  lda #$03
  sta $2101
  ; tiles (region + 1800) to vram 0
  lda #$80
  sta $2115
  rep #$20
  stz $2116
  lda Dir+8,x
  clc
  adc #$1800
  sta $4372
  lda Dir+11,x
  sta $4375
  sep #$20
  lda Dir+10,x
  sta $4374
  lda #$01
  sta $4370
  lda #$18
  sta $4371
  lda #$80
  sta $420B
  ; the map (region + 1040, 32 x 28) to $3800
  rep #$20
  lda #$3800
  sta $2116
  lda Dir+8,x
  clc
  adc #$1040
  sta $4372
  lda #$0700
  sta $4375
  sep #$20
  lda #$80
  sta $420B
  ; colours 0-15 (region + 1020)
  stz $2121
  rep #$20
  lda Dir+8,x
  clc
  adc #$1020
  sta $4372
  lda #$0020
  sta $4375
  sep #$20
  stz $4370
  lda #$22
  sta $4371
  lda #$80
  sta $420B
  ; the party's marker: its tile to $6000, its colours to sprite palette 0
  phx
  rep #$20
  lda #$6000
  sta $2116
  ldx #$0000
FullMark:
  lda Marker,x
  sta $2118
  inx
  inx
  cpx #$0020
  bne FullMark
  sep #$20
  lda #$80
  sta $2121
  ldx #$0000
FullMarkPal:
  lda MarkerPal,x
  sta $2122
  inx
  cpx #$0008
  bne FullMarkPal
  ; every sprite off
  stz $2102
  stz $2103
  ldx #$0080
FullOamOff:
  lda #$00
  sta $2104
  lda #$F0
  sta $2104
  lda #$00
  sta $2104
  sta $2104
  dex
  bne FullOamOff
  ldx #$0020
FullOamHigh:
  stz $2104
  dex
  bne FullOamHigh
  plx
  ; the marker's place: 16 + tile x 7/8, tile x 7/8 (the map is the world at 224 x 224), its middle at 4, 4
  lda $7E11F2
  jsl Scale
  clc
  adc #$0C
  sta MX
  lda $7E11F4
  jsl Scale
  sec
  sbc #$05
  sta MY
  jsl MarkOn
  lda #$01
  sta $4200              ; nmi stays off, the pad is still read
  lda #$00
  sta BLINK
  lda #$01
FullIn:
  jsl WaitVb
  sta $2100
  inc A
  cmp #$10
  bne FullIn
FullRelease:
  jsl WaitVb
  jsl PadAny
  bne FullRelease
FullShow:
  jsl WaitVb
  lda BLINK
  inc A
  sta BLINK
  and #$10
  bne FullHide
  jsl MarkOn
  bra FullPad
FullHide:
  stz $2102
  stz $2103
  lda #$00
  sta $2104
  lda #$F0
  sta $2104
FullPad:
  jsl PadAny
  beq FullShow
  lda #$0F
FullOut:
  jsl WaitVb
  sta $2100
  dec A
  bpl FullOut
  lda #$80
  sta $2100
FullRelease2:
  jsl WaitVb
  jsl PadAny
  bne FullRelease2
  lda #$62
  sta $2101
  lda #$81
  sta $4200
  plb
  plp
  rtl

; A = A - A / 8
Scale:
  sta TMP
  lsr A
  lsr A
  lsr A
  eor #$FF
  sec
  adc TMP
  rtl

; sprite 0 = the marker at MX, MY (DB = $80)
MarkOn:
  stz $2102
  stz $2103
  lda MX
  sta $2104
  lda MY
  sta $2104
  lda #$00
  sta $2104
  lda #$30
  sta $2104
  rtl

; waits for the next vblank (keeps A; DB = $80)
WaitVb:
  pha
WaitVb1:
  lda $4212
  bmi WaitVb1
WaitVb2:
  lda $4212
  bpl WaitVb2
  pla
  rtl

; Z clear when a button is held
PadAny:
  lda $4212
  and #$01
  bne PadAny
  lda $4218
  ora $4219
  rtl

; the marker: a red dot ringed in white and black (8 x 8, colours 1 black, 2 white, 3 red)
Marker:
  db $00,$00,$3C,$00,$42,$3C,$5A,$3C,$5A,$3C,$42,$3C,$3C,$00,$00,$00
  db $00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00,$00
MarkerPal:
  db $00,$00,$00,$00,$FF,$7F,$1F,$00
Dir:

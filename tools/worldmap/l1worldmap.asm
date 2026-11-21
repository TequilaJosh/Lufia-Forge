; Lufia 1 (US): a mini map in a corner of the world map (Start shows or hides it) and a full-screen map (Select) with
; the party's place blinking on it. the pictures are lufia forge's (Core/Maps/L1MapScreens.cs), found through Dir,
; the 16 bytes right after this code:
;   +0 1 when there are pictures, +1 mini map x, +2 mini map y (top left, screen pixels)
;   +3 / +7 the menu's button (lufia forge's menu button setting): 0 = byte $30 (A X L R), 1 = byte $31 (B Y Select
;   Start), and its bit. the hook takes the place of that check
;   +4 long: place names (only lufia forge reads them)
;   +8 long: the region, +11 word: size of the full map's tiles in bytes
; a region: +0000 mini map tiles (sprite table 1 rows 0-7, 4 KB: the map as 20 16x16 sprites in columns 0-9, the
; party's dot at 0A, the full map's marker at 0C), +1000 its colours (sprite palette 3), +1020 the full map's colours,
; +1040 the full map (32 x 28 tilemap), +1800 the full map's tiles (up to 512)
; the field's vram: bg1 map $0000, bg2 map $0800, bg1/2 tiles $1000, bg3 tiles $3000, sprites $4000 (table 1 $5000),
; bg3 map $6000 (boot's register table $80:8190, nothing changes them after). menus and battles fill sprite table 1
; and never put it back, so the nmi sends the mini map up again (a tile row a frame) whenever the field's sprite
; builder stopped for a few frames (only while it runs: battles and menus send sprites of their own)
; HOOK = where the added code goes (any bank: everything is reached by JSL)

MINIOFF = $7E1B00
PREV    = $7E1B01
ONMAP   = $7E1B02
CHUNK   = $7E1B03
MISS    = $7E1B04
BLINK   = $7E1B05
MX      = $7E1B06
MY      = $7E1B07
TMP     = $7E1B08          ; word
ROW     = $7E1B0A
PTR     = $7E1B0C          ; long, read as direct page $0C with D = $1B00
RAN     = $7E1B0F          ; the field's sprite builder ran since the last nmi (the battle and menus send sprites too)

; ================= the field's sprites, after the game's: the mini map
org $81A3D3
  jsl MiniOam            ; was LDA #$FF / STA $3E (sprites ready for the nmi)

; ================= the nmi, after the sprites went up: the mini map's tiles and colours
org $808249
  jsl NmiUp              ; was STZ $3E / LDA $A3

; ================= the field loop's menu check (B), only while the party can walk: Select opens the full map
org $81823E
  jsl MapCheck           ; was LDA $31 / AND #$80. the BEQ after it stays

org HOOK
; A 8-bit, X/Y 16-bit, DB = $01
MiniOam:
  lda #$01
  sta RAN
  ; Start (a new press) shows / hides it, unless Start opens the menu
  lda $7E0031
  and #$10
  sta TMP
  lda Dir+7
  cmp #$10
  bne MiniStart
  lda Dir+3
  beq MiniStart
  lda #$00
  sta TMP
MiniStart:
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
  lda #$00
  sta ONMAP
  lda $7E0D15            ; the world map
  cmp #$01
  bne MiniOut
  lda Dir
  beq MiniOut
  lda #$01
  sta ONMAP
  lda MINIOFF
  cmp #$A5
  beq MiniOut
  lda CHUNK              ; all of it in vram yet
  cmp #$09
  bcc MiniOut
  jsl MiniDraw
MiniOut:
  lda #$FF
  sta $3E
  rtl

; the map: sprites 108-127 (5 x 4 of 16 x 16, table 1 tiles 00 02 .. 08, 20 ..), the dot sprite 107
MiniDraw:
  phx
  ldx #$02BA             ; sprite 108: $010A + 108 x 4
  lda #$00
  sta ROW
MiniRow:
  lda #$00
  sta TMP
MiniCol:
  lda TMP
  asl A
  asl A
  asl A
  asl A
  clc
  adc Dir+1
  sta $7E0000,x
  lda ROW
  asl A
  asl A
  asl A
  asl A
  clc
  adc Dir+2
  sta $7E0001,x
  lda ROW
  asl A
  asl A
  asl A
  asl A
  asl A
  clc
  adc TMP
  adc TMP
  sta $7E0002,x
  lda #$37               ; priority 3, palette 3, table 1
  sta $7E0003,x
  inx
  inx
  inx
  inx
  lda TMP
  inc A
  sta TMP
  cmp #$05
  bne MiniCol
  lda ROW
  inc A
  sta ROW
  cmp #$04
  bne MiniRow
  ; all big (16 x 16)
  lda #$AA
  sta $7E0325
  sta $7E0326
  sta $7E0327
  sta $7E0328
  sta $7E0329
  plx
  ; the dot: off for 8 of every 32 frames
  lda $7E0038
  and #$18
  cmp #$18
  beq MiniDotOff
  rep #$20
  lda $7E07FF            ; the leader's tile x (0-319)
  lsr A
  lsr A
  sep #$20
  clc
  adc Dir+1
  sec
  sbc #$07
  sta $7E02B6
  rep #$20
  lda $7E0802            ; tile y (0-255)
  lsr A
  lsr A
  sep #$20
  clc
  adc Dir+2
  sec
  sbc #$08
  sta $7E02B7
  lda #$0A
  sta $7E02B8
  lda #$37
  sta $7E02B9
  lda $7E0324
  and #$3F
  ora #$80
  sta $7E0324
MiniDotOff:
  rtl

; ================= nmi (A 8-bit, X/Y 16-bit, DB = 0): one tile row of the mini map a frame, then its colours
NmiUp:
  lda RAN
  bne NmiRan
  lda MISS
  cmp #$04
  bcs NmiGone
  inc A
  sta MISS
  brl NmiOut
NmiGone:
  lda #$00
  sta CHUNK
  brl NmiOut
NmiRan:
  lda #$00
  sta RAN
  sta MISS
  lda ONMAP
  beq NmiGone
  lda CHUNK
  cmp #$09
  bcc NmiWork
  brl NmiOut
NmiWork:
  cmp #$08
  beq NmiColours
  ; row CHUNK: 512 bytes from region + CHUNK x 512 to vram $5000 + CHUNK x $100
  rep #$20
  and #$00FF
  xba
  sta TMP                ; CHUNK x $100
  clc
  adc #$5000
  sta $2116
  lda TMP
  asl A
  clc
  adc Dir+8
  sta $4372
  lda #$0200
  sta $4375
  sep #$20
  lda #$80
  sta $2115
  lda #$01
  sta $4370
  lda #$18
  sta $4371
  bra NmiGo
NmiColours:
  ; 32 bytes from region + 1000 to colours 176-191 (sprite palette 3)
  lda #$B0
  sta $2121
  rep #$20
  lda Dir+8
  clc
  adc #$1000
  sta $4372
  lda #$0020
  sta $4375
  sep #$20
  lda #$00
  sta $4370
  lda #$22
  sta $4371
NmiGo:
  lda Dir+10
  sta $4374
  lda #$80
  sta $420B
  ; channel 7 the way the game set it for its sprites
  lda #$00
  sta $4370
  lda #$04
  sta $4371
  lda #$7E
  sta $4374
  lda CHUNK
  cmp #$08
  bne NmiNext
  ; the colours also into the game's copy ($7E:033F + 176 x 2), so its uploads and fades keep them
  phy
  phd
  pea $1B00
  pld
  rep #$20
  lda Dir+8
  clc
  adc #$1000
  sta $0C
  sep #$20
  lda Dir+10
  sta $0E
  rep #$20
  ldy #$001E
NmiCopy:
  lda [$0C],y
  sta $049F,y
  dey
  dey
  bpl NmiCopy
  sep #$20
  pld
  ply
NmiNext:
  lda CHUNK
  inc A
  sta CHUNK
NmiOut:
  stz $3E
  lda $A3
  rtl

; ================= Select: the full map (A / X 8-bit, DB = $01). Z set = no menu this frame
MapCheck:
  php
  sep #$20
  lda $7E0D15
  cmp #$01
  bne MapNo
  lda Dir
  beq MapNo
  lda Dir+7              ; not when Select opens the menu
  cmp #$20
  bne MapSelect
  lda Dir+3
  bne MapNo
MapSelect:
  lda $7E0035            ; Select pressed and still held
  and $7E0031
  and #$20
  beq MapNo
  lda $7E0035
  and #$DF
  sta $7E0035
  rep #$10
  jsl FullMap
  plp
  lda #$00
  rtl
MapNo:
  plp
  lda Dir+3              ; the menu's button held (X is free here: the game loads it again)
  tax
  lda $7E0030,x
  and Dir+7
  rtl

; A 8-bit, X/Y 16-bit. our own loop with the nmi off, then the field's registers put back
FullMap:
  php
  phb
  lda #$80
  pha
  plb
  lda #$01
  sta $4200              ; no nmi, the pad is still read
  lda #$0F
FullOut1:
  jsl WaitVb
  sta $2100
  dec A
  bpl FullOut1
  lda #$80
  sta $2100
  ; bg1: map at $3800, tiles at $6000 (bg3's map at $6000-$63FF is empty while walking: cleared again after)
  lda #$38
  sta $2107
  lda #$16
  sta $210B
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
  lda #$80
  sta $2115
  ; tiles
  rep #$20
  lda #$6000
  sta $2116
  lda Dir+8
  clc
  adc #$1800
  sta $4372
  lda Dir+11
  sta $4375
  sep #$20
  lda Dir+10
  sta $4374
  lda #$01
  sta $4370
  lda #$18
  sta $4371
  lda #$80
  sta $420B
  ; the map
  rep #$20
  lda #$3800
  sta $2116
  lda Dir+8
  clc
  adc #$1040
  sta $4372
  lda #$0700
  sta $4375
  sep #$20
  lda #$80
  sta $420B
  ; its colours (0-15)
  stz $2121
  rep #$20
  lda Dir+8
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
  ; the marker's tile (region, table 1 tile 0C: 32 bytes at +$0180) to vram $50C0 and the mini map's colours
  rep #$20
  lda #$50C0
  sta $2116
  lda Dir+8
  clc
  adc #$0180
  sta $4372
  lda #$0020
  sta $4375
  sep #$20
  lda #$01
  sta $4370
  lda #$18
  sta $4371
  lda #$80
  sta $420B
  lda #$B0
  sta $2121
  rep #$20
  lda Dir+8
  clc
  adc #$1000
  sta $4372
  lda #$0020
  sta $4375
  sep #$20
  stz $4370
  lda #$22
  sta $4371
  lda #$80
  sta $420B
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
  ; the marker's place: 8 + x x 3/4 - 4, 16 + y x 3/4 - 4
  rep #$20
  lda $7E07FF
  lsr A
  lsr A
  sta TMP
  lda $7E07FF
  sec
  sbc TMP
  clc
  adc #$0004
  sep #$20
  sta MX
  rep #$20
  lda $7E0802
  lsr A
  lsr A
  sta TMP
  lda $7E0802
  sec
  sbc TMP
  clc
  adc #$000B
  sep #$20
  sta MY
  jsl MarkOn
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
  ; the field's registers back (boot's values, and its copies of the others)
  lda #$01
  sta $2107
  lda #$11
  sta $210B
  lda $7E033B
  sta $212C
  lda $7E033C
  sta $212D
  lda $7E033D
  sta $2130
  lda $7E033E
  sta $2131
  ; bg3's map empty again
  rep #$20
  lda #$6000
  sta $2116
  lda #$0800
  sta $4375
  sep #$20
  lda #$09               ; one byte, 2 registers
  sta $4370
  lda #$18
  sta $4371
  rep #$20
  lda Dir+8              ; the mini map's colour 0: a 0 word
  clc
  adc #$1000
  sta $4372
  sep #$20
  lda Dir+10
  sta $4374
  lda #$80
  sta $420B
  ; colours 0-15 from the game's copy
  stz $2121
  rep #$20
  lda #$033F
  sta $4372
  lda #$0020
  sta $4375
  sep #$20
  lda #$7E
  sta $4374
  stz $4370
  lda #$22
  sta $4371
  lda #$80
  sta $420B
  ; the field's own nmi again (scroll, sprites next frame), then the screen back up
  lda #$81
  sta $4200
  lda #$00
FullBack:
  jsl WaitVb
  sta $2100
  inc A
  cmp #$10
  bne FullBack
  plb
  plp
  rtl

; sprite 0 = the marker (8 x 8, table 1 tile 0C, palette 3) at MX, MY (DB = $80)
MarkOn:
  stz $2102
  stz $2103
  lda MX
  sta $2104
  lda MY
  sta $2104
  lda #$0C
  sta $2104
  lda #$37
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

Dir:

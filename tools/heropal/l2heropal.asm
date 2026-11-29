; Lufia II (US): new colour sets for the heroes' battle sprites (Lufia Forge, 2026-11-28). HOOK = where the added code
; goes (any bank; reached by JSL / JML only). "fill n" lines are zero bytes (gen.py expands them).
;
; The game has two: $97:CCF8 (most heroes) and $97:CD18 (Guy's). A hero's choice is a byte in two tables, $97:B411 for
; battles and $86:9165 for the menus (the 10 heroes patch keeps a new hero's in its own data). Here a choice can be any
; set: 0 and 1 are the game's, 2 up are this patch's (Pal + (n - 2) * 32).
; - menus give every party member a colour row of its own (LoadPartyPalettes $86:911F copies 32 bytes from bank $97 per
;   member): a choice from 2 up is copied from Pal instead
; - a battle has only two rows for heroes (sprite palettes 4 and 5; 6 is the hit flash, 7 the capsule monster), picked
;   by each hero's byte at $139C + 13 * place (0 / 1). right after the game fills those bytes with the choices (battle
;   start $81:8573, the formation swap $81:CA29) they become rows: the lowest choice in the party gets row 0, the next
;   one row 1, any other choice row 0. LoadHeroSpritePalettes ($85:8AAF) then loads those two sets
; RAM: $7F:FEE0 = $A5 once a battle picked its sets, $7F:FEE1 / $7F:FEE2 = the sets in rows 0 and 1

R_MAGIC = $7FFEE0
R_ROW0  = $7FFEE1
R_ROW1  = $7FFEE2

; ---------------------------------------------------------------- the game's code
; battle start: after the loop that puts each hero's choice in $139C (STZ $15A8 / STZ $15A9 moved into FixStart)
org $81858C
  jsl FixStart
  nop
  nop

; the formation swap in the command phase: after its loop (JSL RefreshStatusIcons moved into FixSwap)
org $81CA3E
  jsl FixSwap

; LoadHeroSpritePalettes: the two rows from the sets the battle picked (was a 64-byte copy from $97:CCF8)
org $858ABF
  jml LoadRows

; LoadPartyPalettes: A = the member's choice. 0 / 1 go on to the game's copy from bank $97, 2 up are copied here
org $86913E
  jml MenuCopy

; ---------------------------------------------------------------- added code
org HOOK

FixStart:                ; m8 x16
  jsl FixRows
  stz $15A8
  stz $15A9
  rtl

FixSwap:                 ; m8 x16
  jsl FixRows
  jml $8591A1

; $139C + 13 * place: the heroes' choices -> rows 0 / 1 (places with no hero, $153D = FF, are left alone)
FixRows:
  php
  sep #$20
  rep #$10
  phb
  phx
  phy
  lda #$7E
  pha
  plb
  lda #$FF
  sta R_ROW0
  sta R_ROW1
  ldy #$0000             ; the lowest choice
  ldx #$0000
FrLow:
  lda $153D,y
  cmp #$FF
  beq FrLowN
  lda $139C,x
  cmp R_ROW0
  bcs FrLowN
  sta R_ROW0
FrLowN:
  jsl Next13
  iny
  cpy #$0004
  bne FrLow
  ldy #$0000             ; the next one above it
  ldx #$0000
FrSec:
  lda $153D,y
  cmp #$FF
  beq FrSecN
  lda $139C,x
  cmp R_ROW0
  beq FrSecN
  cmp R_ROW1
  bcs FrSecN
  sta R_ROW1
FrSecN:
  jsl Next13
  iny
  cpy #$0004
  bne FrSec
  lda R_ROW0             ; no hero: the game's sets
  cmp #$FF
  bne FrHave0
  lda #$00
  sta R_ROW0
FrHave0:
  lda R_ROW1             ; one set only: row 1 keeps Guy's
  cmp #$FF
  bne FrHave1
  lda #$01
  sta R_ROW1
FrHave1:
  ldy #$0000             ; the rows
  ldx #$0000
FrSet:
  lda $153D,y
  cmp #$FF
  beq FrSetN
  lda $139C,x
  cmp R_ROW0
  beq FrRow0
  cmp R_ROW1
  bne FrRow0
  lda #$01
  bra FrPut
FrRow0:
  lda #$00
FrPut:
  sta $139C,x
FrSetN:
  jsl Next13
  iny
  cpy #$0004
  bne FrSet
  lda #$A5
  sta R_MAGIC
  ply
  plx
  plb
  plp
  rtl

Next13:                  ; X += 13 (m8 x16 in and out)
  rep #$20
  txa
  clc
  adc #$000D
  tax
  sep #$20
  rtl

; LoadHeroSpritePalettes, m8 x16, DB = $97, $2180 set to $7F:F35B: 64 bytes, then the game's code on
LoadRows:
  lda R_MAGIC
  cmp #$A5
  beq LrHave
  lda #$00
  sta R_ROW0
  lda #$01
  sta R_ROW1
LrHave:
  lda R_ROW0
  jsl SendSet
  lda R_ROW1
  jsl SendSet
  jml $858ACE

; A (8-bit) = a set: its 32 bytes to $2180 (m8 x16; X, Y changed)
SendSet:
  cmp #$02
  bcs SsNew
SsGame:
  rep #$20
  and #$00FF
  asl A
  asl A
  asl A
  asl A
  asl A
  tax
  sep #$20
  ldy #$0020
SsGameL:
  lda $97CCF8,x
  sta $002180
  inx
  dey
  bne SsGameL
  rtl
SsNew:
  sec
  sbc #$02
  cmp Count
  bcc SsHave
  lda #$00               ; a set that isn't there: the game's first
  bra SsGame
SsHave:
  rep #$20
  and #$00FF
  asl A
  asl A
  asl A
  asl A
  asl A
  tax
  sep #$20
  ldy #$0020
SsNewL:
  lda Pal,x
  sta $002180
  inx
  dey
  bne SsNewL
  rtl

; LoadPartyPalettes $86:913E, m16 x16, A = the choice, DB pushed (the game's PLB at $86:9153 takes it back)
MenuCopy:
  and #$00FF
  cmp #$0002
  bcc McGame
  sec
  sbc #$0002
  cmp Count
  bcc McNew
  lda #$0000             ; a set that isn't there: the game's first
McGame:
  asl A
  asl A
  asl A
  asl A
  asl A
  clc
  adc #$CCF8
  tax
  ldy $02
  lda #$001F
  jml $869150            ; the game's MVN from bank $97
McNew:
  asl A
  asl A
  asl A
  asl A
  asl A
  tax
  ldy $02
  sep #$20
  lda #$00
  pha
  plb
McNewL:
  lda Pal,x
  sta $0000,y
  inx
  iny
  txa
  and #$1F
  bne McNewL
  rep #$20
  jml $869153

; ---------------------------------------------------------------- the sets: Lufia Forge fills these
PalData:
  db $4C,$46,$48,$50     ; "LFHP"
Count:
  dw $0000               ; how many sets from 2 up
Pal:
  fill 960               ; 30 sets of 16 colours
PalDataEnd:

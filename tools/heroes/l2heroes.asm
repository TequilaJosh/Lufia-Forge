; Lufia II (US): up to 10 playable heroes (Lufia Forge, 2026-11-28). HOOK = where the added code goes (any bank; it is
; reached by JSL / JML only). "fill n" lines are zero bytes (gen.py expands them).
;
; The game keeps 7 hero blocks in low RAM ($7E:0BAD + slot * $BE) and every party list holds slot numbers 0-6. That
; stays as it is. Heroes 7-9 are new: a hero who isn't in the party can be moved out of its slot into cartridge RAM so
; another hero takes the slot. A table in cartridge RAM says which hero is in each slot.
; - event commands that name a hero (14 hero checks, 23, 29, B9, BA, 2B, 2C) and actor ids 7-9 turn the real hero
;   (0-9) into a slot, moving the hero into one first when it isn't in a slot
; - everything that picks per-hero data from a slot number (battle palette, sprite sheet, swing and cast animations,
;   level-up growth / start stats / EXP curve, map sprite, menu sprite sheet and palette, who can equip / learn) asks
;   the table which hero is there
; - the cartridge RAM grows to 32 KB (header 03 -> 05); the boot check that wants 8 KB mirrored at $70:2000 becomes a
;   set-up of the table. Each save slot gets a copy of the table and the stored heroes ($70:3000 + slot * $800), with a
;   sum of the save's bytes, so an old save (or one made without the patch) loads with every hero in its own slot
; - a new hero's first block is made by the game's own new-game code (InitHeroBlock $81:ED8E) from its record, the first
;   time it gets a slot
;
; Cartridge RAM ($70:2000, laid out like a save copy):
;   +00 "LFHX"  +04 sum (save copies)  +06 slot -> hero (7)  +0D new heroes made (bit h-7)  +10 stored blocks, hero * $C0
; Working bytes at $70:2800.

W_SIG   = $702000
W_SUM   = $702004
W_SLOT  = $702006
W_BUILT = $70200D
W_STORE = $702010
V_H     = $702800          ; the hero being placed
V_S     = $702801          ; the slot it gets
V_K     = $702802          ; loop slot
V_B4    = $702804          ; $B4 kept while the level-up code uses a long pointer
V_TMP   = $702806          ; word
V_TMP2  = $702808          ; word
V_FA    = $70280A          ; $09FA kept while a hero is made
V_DP    = $702810          ; $B2-$BB kept while a hero is made
V_BUF   = $702880          ; $7E:161B (64 bytes) kept while a hero's record sits there

; ---------------------------------------------------------------- the game's code
; boot: the check that the cartridge RAM mirrors at $70:2000 (8 KB) -> set up the table, then the normal start
org $80809A
  jsl BootX
  bra $8080AF

; header: 32 KB of cartridge RAM
org $80FFD8
  db $05

; event commands: the hero byte goes through HeroSlot
org $80A1CC
  jsr ReadHero           ; ScriptHeroRecord (command 14's hero checks)
org $80A489
  jsr ReadHero           ; 23 learn a spell
org $80A50B
  jsr ReadHero           ; BA take off equipment
org $80A5C8
  jsr ReadHero           ; 2B joins
org $80A5FF
  jsr ReadHero           ; 2C leaves
org $80A4F0
  jsr ReadHeroX2         ; B9 fill the IP gauge
org $80A54A
  jsr ReadHeroX2         ; 29 raise a stat

; actor lookups: actor ids 7-9 are the new heroes
org $80BF6F
  jml FindShown2
org $80BF92
  jml Find2

; save: the 7 slot blocks go into the store too, then the table and the store into the save slot's copy
org $8090D7
  jsl SaveX

; loading a save (UnpackSaveData, from the file screen and LoadSaveSlot): the copy whose sum matches the save brings
; the table back first (unpacking works out stats from growth), then the slots holding another hero get its saved
; block (the save keeps only maxim's name; the rest of each block comes from the slot's new-game record)
org $85C614
  jsl UnpackPre
org $85C749
  jsl UnpackPost
  nop
  nop
  nop
  nop

; new game (NewGameParty; UnpackSaveData calls the hero set-up too, so not there): every hero in its own slot
org $81EC3C
  jsl NewParty

; battle: sprite palette choice (2 places), sprite sheet, swing and cast animations
org $81856F
  jsl PalOfA
org $81CA25
  jsl PalOfA
org $81BB91
  jsl SheetOfX
  bra $81BBAB
org $8194D7
  jsl StyleOfX
org $81B031
  jsl StyleOfAx

; level-up: growth through a long pointer, start stats, the EXP curve
org $81F8B2
  jsl GrowthPtr
  nop
  nop
  nop
  nop
  nop
org $81F8DA
  db $B7
org $81F8E9
  db $B7
org $81F8F8
  db $B7
org $81F907
  db $B7
org $81F916
  db $B7
org $81F925
  db $B7
org $81F934
  db $B7
org $81F95B
  jml StartAdd
org $81F9F4
  jsl CurveSlot

; field: the walking party's sprite
org $84822A
  jsl PartyActor
  nop

; menus: sprite sheet and palette
org $868F7F
  jsl MenuSheet
  bra $868F94
org $869132
  jsl MenuPal
  phb
  bra $86913E

; the file screen: a file's party sprites (by slot, from the file's header copy)
org $82F3D0
  jsl FileHero
  nop
  nop

; who can equip / learn
org $82BE39
  jsl EquipOK22
  nop
org $82E56B
  jsl EquipOKY
  nop
  nop
org $82E6C2
  jsl LearnOKY
  nop
  nop
org $82FD59
  jsl LearnOK22
  nop
  nop
  nop
  nop
  nop

; ---------------------------------------------------------------- bank $80's unused bytes (after the extra flags')
org $809BE8
ReadHero:                ; the next script byte, a hero, as its slot
  jsr $C0B7
  jsl HeroSlot
  rts
ReadHeroX2:              ; the same, X = slot * 2
  jsr ReadHero
  xba
  lda #$00
  xba
  asl A
  tax
  rts

; ---------------------------------------------------------------- added code
org HOOK

; A (8-bit) = a hero 0-9: its slot, moving it into one when it has none. other values come back as they are
HeroSlot:
  php
  sep #$20
  rep #$10
  phx
  phy
  phb
  cmp #$0A
  bcs HsOut
  jsl SwapIn
HsOut:
  plb
  ply
  plx
  plp
  rtl

; A (8-bit) = hero 0-9 -> A = its slot (m8 x16 in)
SwapIn:
  sta V_H
  ldx #$0000
SiFind:
  lda W_SLOT,x
  cmp V_H
  beq SiHave
  inx
  cpx #$0007
  bne SiFind
  ; its own slot, when that one is free
  lda V_H
  cmp #$07
  bcs SiNew
  jsl FreeA
  bcs SiNew
  lda V_H
  sta V_S
  bra SiDo
SiNew:
  ; a slot holding a new hero who isn't with the party
  lda #$06
  sta V_K
SiNewL:
  lda V_K
  rep #$20
  and #$00FF
  tax
  sep #$20
  lda W_SLOT,x
  cmp #$07
  bcc SiNewN
  lda V_K
  jsl FreeA
  bcs SiNewN
  lda V_K
  sta V_S
  bra SiDo
SiNewN:
  lda V_K
  dec A
  sta V_K
  bne SiNewL
  ; any slot whose hero isn't with the party
  lda #$06
  sta V_K
SiAnyL:
  lda V_K
  jsl FreeA
  bcs SiAnyN
  lda V_K
  sta V_S
  bra SiDo
SiAnyN:
  lda V_K
  dec A
  sta V_K
  bne SiAnyL
  lda #$06               ; (can't happen: 4 party members leave 3 slots)
  rtl
SiHave:
  txa
  rtl
SiDo:
  jsl BlockToStore
  lda V_S
  rep #$20
  and #$00FF
  tax
  sep #$20
  lda V_H
  sta W_SLOT,x
  ; a new hero's first time: make its block
  cmp #$07
  bcc SiOld
  sec
  sbc #$07
  rep #$20
  and #$00FF
  tax
  sep #$20
  lda BitTab,x
  and W_BUILT
  bne SiOld
  lda BitTab,x
  ora W_BUILT
  sta W_BUILT
  jsl BuildHero
  bra SiDone
SiOld:
  jsl StoreToBlock
SiDone:
  jsl $82994E            ; the stats of every block again (equipment)
  lda V_S
  rtl

; A (8-bit) = slot: carry clear when its hero isn't with the party (slot 0, Maxim's, never is)
FreeA:
  phx
  cmp #$00
  beq FaNo
  ldx #$0000
FaP:
  cmp $7E0A7B,x
  beq FaNo
  inx
  cpx #$0004
  bne FaP
  ldx #$0000
FaW:
  cmp $7E0926,x
  beq FaNo
  inx
  cpx #$0005
  bne FaW
  plx
  clc
  rtl
FaNo:
  plx
  sec
  rtl

; the block of slot V_S -> the store of the hero in it (m8 x16)
BlockToStore:
  php
  rep #$30
  phb
  lda V_S
  and #$00FF
  asl A
  tax
  lda SlotBlockTab,x
  sta V_TMP
  lda V_S
  and #$00FF
  tax
  lda W_SLOT,x
  and #$00FF
  jsl StoreAddr
  tay
  lda V_TMP
  tax
  lda #$00BD
  mvn $7E,$70
  plb
  plp
  rtl

; the store of the hero in slot V_S -> its block
StoreToBlock:
  php
  rep #$30
  phb
  lda V_S
  and #$00FF
  asl A
  tax
  lda SlotBlockTab,x
  sta V_TMP
  lda V_S
  and #$00FF
  tax
  lda W_SLOT,x
  and #$00FF
  jsl StoreAddr
  tax
  lda V_TMP
  tay
  lda #$00BD
  mvn $70,$7E
  plb
  plp
  rtl

; A (16-bit) = hero -> A = its store's address in bank $70
StoreAddr:
  asl A
  asl A
  asl A
  asl A
  asl A
  asl A
  sta V_TMP2
  asl A
  clc
  adc V_TMP2
  clc
  adc #$2010
  rtl

; makes new hero V_H's block in slot V_S from its record, with the game's new-game code (m8 x16)
BuildHero:
  php
  phb
  rep #$30
  ; keep $7E:161B (the record goes there) and $B2-$BB
  ldx #$161B
  ldy #$2880
  lda #$003F
  mvn $7E,$70
  lda $B2
  sta V_DP
  lda $B4
  sta V_DP+2
  lda $B6
  sta V_DP+4
  lda $B8
  sta V_DP+6
  lda $BA
  sta V_DP+8
  lda $7E09FA
  sta V_FA
  ; the record -> $7E:161B
  pea $7E7E
  plb
  plb
  lda V_H
  and #$00FF
  sec
  sbc #$0007
  asl A
  asl A
  asl A
  asl A
  asl A
  asl A
  tax
  ldy #$0000
  sep #$20
BhCopy:
  lda RecX,x
  sta $161B,y
  inx
  iny
  cpy #$0040
  bne BhCopy
  ; as the new game sets them ($81:EC5B)
  rep #$30
  lda #$F44E
  sta $B8
  lda #$F4D6
  sta $B5
  sep #$20
  lda #$7F
  sta $BA
  sta $B7
  rep #$20
  lda V_S
  and #$00FF
  sta $09FA
  asl A
  tax
  lda SlotBlockTab,x
  tay
  ldx #$161B
  pea $8585
  plb
  plb
  ; InitHeroBlock ends with RTS: it returns to $81:F978, an RTL, which comes back here
  phk
  per BhRet-1
  pea $F977
  jml $81ED8E
BhRet:
  rep #$30
  lda V_FA
  sta $7E09FA
  lda V_DP
  sta $B2
  lda V_DP+2
  sta $B4
  lda V_DP+4
  sta $B6
  lda V_DP+6
  sta $B8
  lda V_DP+8
  sta $BA
  ldx #$2880
  ldy #$161B
  lda #$003F
  mvn $70,$7E
  plb
  plp
  rtl

; A (8-bit) = slot 0-6 -> A = the hero in it, carry set when that's a new hero (7-9). other values: as they are,
; carry clear. call with A 8-bit
HeroOfSlot:
  cmp #$07
  bcs HoPass
  phx
  php
  sep #$30
  tax
  lda W_SLOT,x
  plp
  plx
  cmp #$07
  rtl
HoPass:
  clc
  rtl

; every hero in its own slot, no new hero made yet
ResetWork:
  php
  sep #$20
  rep #$10
  lda #$4C
  sta W_SIG
  lda #$46
  sta W_SIG+1
  lda #$48
  sta W_SIG+2
  lda #$58
  sta W_SIG+3
  ldx #$0000
RwL:
  txa
  sta W_SLOT,x
  inx
  cpx #$0007
  bne RwL
  lda #$00
  sta W_BUILT
  plp
  rtl

BootX:
  jsl ResetWork
  rtl

NewParty:
  jsl ResetWork
  jml $81EC56

; A (16-bit) = the sum of the save buffer's words $7E:3804-$3FFF (+ $5A5A)
BufSum:
  ldx #$3804
  lda #$5A5A
BsL:
  clc
  adc $7E0000,x
  inx
  inx
  cpx #$4000
  bne BsL
  rtl

; A = slot -> X = its copy's address in bank $70
SaveCopyAt:
  and #$0003
  xba
  asl A
  asl A
  asl A
  clc
  adc #$3000
  tax
  rtl

UnpackPre:               ; m8 x16
  php
  rep #$30
  phb
  jsl BufSum
  sta V_TMP
  ldx #$3000
UpFind:
  lda $700000,x
  cmp #$464C
  bne UpNext
  lda $700002,x
  cmp #$5848
  bne UpNext
  lda $700004,x
  cmp V_TMP
  bne UpNext
  ldy #$2000
  lda #$078F
  mvn $70,$70
  bra UpGo
UpNext:
  txa
  clc
  adc #$0800
  tax
  cpx #$5000
  bne UpFind
  jsl ResetWork
UpGo:
  plb
  plp
  jml $81EC56

UnpackPost:              ; m8 x16, DB = $7E: the end of UnpackSaveData
  lda $22
  beq UqOk
  jsl $81EC56            ; (the game's: the save's checksum was wrong)
  rtl
UqOk:
  lda #$01
  sta V_K
UqL:
  lda V_K
  rep #$20
  and #$00FF
  tax
  sep #$20
  lda W_SLOT,x
  cmp V_K
  beq UqN
  lda V_K
  sta V_S
  jsl StoreToBlock
UqN:
  lda V_K
  inc A
  sta V_K
  cmp #$07
  bne UqL
  jsl $82994E
  rtl

SaveX:
  jsl $85C954
  php
  sep #$20
  rep #$10
  phb
  lda #$00
  sta V_K
SxL:
  lda V_K
  sta V_S
  jsl BlockToStore
  lda V_K
  inc A
  sta V_K
  cmp #$07
  bne SxL
  rep #$30
  jsl BufSum
  sta W_SUM
  lda $06,s              ; the slot (pushed at $80:90D2)
  jsl SaveCopyAt
  txy
  ldx #$2000
  lda #$078F
  mvn $70,$70
  plb
  plp
  rtl

; ---- battle
PalOfA:                  ; A = slot (from $153D): Y = A, A = the palette choice of its hero
  tay
  jsl HeroOfSlot
  bcs PaExt
  phx
  php
  sep #$30
  tax
  lda $97B411,x
  plp
  plx
  rtl
PaExt:
  phx
  php
  sep #$30
  sbc #$07
  tax
  lda PalX,x
  plp
  plx
  rtl

SheetOfX:                ; X = battle slot: Y / A = its hero's sprite sheet (long address)
  lda $7E153D,x
  jsl HeroOfSlot
  bcs ShExt
  rep #$30
  and #$00FF
  sta V_TMP
  asl A
  clc
  adc V_TMP
  tax
  lda $8EE5C2,x
  tay
  sep #$20
  lda $8EE5C4,x
  rtl
ShExt:
  ; a new hero's sheet sits in added space (banks $C0 up), where $2180 isn't the WRAM port: the game's copy (data bank
  ; = the sheet's, STA $2180) would write into nothing. so the pose gets copied here, writing $00:2180, and the game's
  ; routine returns at once ($81:BBDF, its RTS)
  rep #$30
  and #$00FF
  sec
  sbc #$0007
  sta V_TMP
  asl A
  clc
  adc V_TMP
  tax
  lda SheetX,x
  clc
  adc $13                ; the pose
  tay
  sep #$20
  lda SheetX+2,x
  phb
  pha
  plb
  ldx #$0100
ShC1:
  lda $0000,y
  sta $002180
  iny
  dex
  bne ShC1
  rep #$20
  lda $15
  clc
  adc #$0200
  sta $002181
  sep #$20
  ldx #$0100
ShC2:
  lda $0000,y
  sta $002180
  iny
  dex
  bne ShC2
  plb
  rep #$20
  lda #$BBDE             ; RTL goes on at $81:BBDF
  sta $01,s
  sep #$20
  rtl

StyleOfH:                ; A = hero, carry from HeroOfSlot: a new hero's animations are another hero's
  bcc SoOut
  phx
  php
  sep #$30
  sbc #$07
  tax
  lda StyleX,x
  plp
  plx
SoOut:
  rtl

StyleOfX:                ; X = battle slot
  lda $7E153D,x
  jsl HeroOfSlot
  jsl StyleOfH
  rtl

StyleOfAx:               ; A = battle slot (X 8-bit): X = A, A = its hero's cast animation hero
  tax
  lda $7E153D,x
  jsl HeroOfSlot
  jsl StyleOfH
  rtl

; ---- level-up
Mul70:                   ; A (16-bit) * $70
  asl A
  asl A
  asl A
  asl A
  sta V_TMP
  asl A
  asl A
  asl A
  sec
  sbc V_TMP
  rtl

Mul14:                   ; A (16-bit) * 14
  asl A
  sta V_TMP
  asl A
  asl A
  asl A
  sec
  sbc V_TMP
  rtl

GrowthPtr:               ; $B2-$B4 = the growth table of the hero in slot $09FA (A 16-bit in and out)
  sep #$20
  lda $B4
  sta V_B4
  lda $7E09FA
  jsl HeroOfSlot
  bcs GpExt
  rep #$20
  and #$00FF
  jsl Mul70
  clc
  adc #$B62C
  sta $B2
  sep #$20
  lda #$97
  sta $B4
  rep #$20
  rtl
GpExt:
  rep #$20
  and #$00FF
  sec
  sbc #$0007
  jsl Mul70
  sta V_TMP2
  lda PtrGrowth
  clc
  adc V_TMP2
  sta $B2
  sep #$20
  lda PtrGrowth+2
  sta $B4
  rep #$20
  rtl

StartAdd:                ; the end of StatsForLevel: + the start stats of the hero in slot $09FA (m8 x16)
  lda $7E09FA
  jsl HeroOfSlot
  bcs SaExt
  rep #$20
  and #$00FF
  jsl Mul14
  clc
  adc #$B93C
  sta $B2
  sep #$20
  lda #$97
  sta $B4
  bra SaGo
SaExt:
  rep #$20
  and #$00FF
  sec
  sbc #$0007
  jsl Mul14
  sta V_TMP2
  lda PtrStart
  clc
  adc V_TMP2
  sta $B2
  sep #$20
  lda PtrStart+2
  sta $B4
SaGo:
  ldx #$0000
  txy
SaL:
  lda [$B2],y
  clc
  adc $7E0A1C,x
  sta $7E0A1C,x
  bcc SaN
  lda $7E0A1D,x
  inc A
  sta $7E0A1D,x
SaN:
  iny
  iny
  inx
  inx
  cpx #$000E
  bne SaL
  lda V_B4
  sta $B4
  ply
  plx
  rtl

CurveSlot:               ; ExpForLevel: A = the hero whose EXP curve the hero in slot $09FA uses
  tdc
  lda $7E09FA
  jsl HeroOfSlot
  jsl StyleOfH
  rtl

; ---- field and menus
PartyActor:              ; A = slot of a walking party member: its actor id, $54 = its sprite
  sta $05FA,y
  jsl HeroOfSlot
  bcc PtOut
  phx
  php
  sep #$30
  sbc #$07
  tax
  lda MapSprX,x
  plp
  plx
PtOut:
  sta $54
  rtl

MenuSheet:               ; X = party place: $1B / A (16-bit out) = its hero's sprite sheet
  lda $7E0A7B,x
  jsl HeroOfSlot
  bcs MsExt
  rep #$30
  and #$00FF
  sta V_TMP
  asl A
  clc
  adc V_TMP
  tax
  sep #$20
  lda $8EE5C4,x
  sta $1B
  rep #$20
  lda $8EE5C2,x
  rtl
MsExt:
  rep #$30
  and #$00FF
  sec
  sbc #$0007
  sta V_TMP
  asl A
  clc
  adc V_TMP
  tax
  sep #$20
  lda SheetX+2,x
  sta $1B
  rep #$20
  lda SheetX,x
  rtl

MenuPal:                 ; X = party place (16-bit A out): its hero's palette choice
  sep #$20
  lda $7E0A7B,x
  jsl HeroOfSlot
  bcs MpExt
  rep #$30
  and #$00FF
  tax
  lda $869165,x
  rtl
MpExt:
  rep #$30
  and #$00FF
  sec
  sbc #$0007
  tax
  lda PalX,x
  rtl

FileHero:                ; [$1C] = a file's header ($7E:A5F3 + file * $12), Y = 7-10: its party's sprite
  lda [$1C],y
  cmp #$07
  bcs FhGo
  phx
  phy
  php
  sta V_TMP2
  rep #$30
  lda $1C
  sec
  sbc #$A5F3
  ldx #$3000
FhN:
  cmp #$0012
  bcc FhHave
  sbc #$0012
  sta V_TMP
  txa
  clc
  adc #$0800
  tax
  lda V_TMP
  bra FhN
FhHave:
  lda $700000,x
  cmp #$464C
  bne FhOwn
  lda V_TMP2
  and #$00FF
  sta V_TMP
  txa
  clc
  adc V_TMP
  tax
  sep #$20
  lda $700006,x
  cmp #$07
  bcc FhDone
  sec
  sbc #$07
  rep #$20
  and #$00FF
  tax
  sep #$20
  lda LookX,x
  bra FhDone
FhOwn:
  sep #$20
  lda V_TMP2
FhDone:
  plp
  ply
  plx
FhGo:
  jsl $868CF5
  rtl

; ---- who can equip / learn. A = hero, carry from HeroOfSlot -> A (8-bit) = 0 when it can't
CanEquipH:
  phx
  php
  bcs CeExt
  sep #$30
  tax
  lda BitTab,x
  and $7E0B8C
  plp
  plx
  rtl
CeExt:
  sep #$20
  rep #$10
  sbc #$07
  pha
  rep #$20
  lda $7E0A06
  and #$01FF
  tax
  sep #$20
  lda EquipExt,x
  sta V_TMP
  pla
  rep #$20
  and #$00FF
  tax
  sep #$20
  lda BitTab,x
  and V_TMP
  plp
  plx
  rtl

CanLearnH:
  phx
  php
  bcs ClExt
  sep #$30
  tax
  lda BitTab,x
  and $7E0B82
  plp
  plx
  rtl
ClExt:
  sep #$20
  rep #$10
  sbc #$07
  pha
  rep #$20
  lda $7E0A0B
  and #$00FF
  tax
  sep #$20
  lda LearnExt,x
  sta V_TMP
  pla
  rep #$20
  and #$00FF
  tax
  sep #$20
  lda BitTab,x
  and V_TMP
  plp
  plx
  rtl

EquipOK22:               ; the EQUIP list (A 16-bit): party place $22, item $0A06. Z set when it can't
  php
  sep #$20
  rep #$10
  ldx $22
  lda $7E0A7B,x
  jsl HeroOfSlot
  jsl CanEquipH
  plp
  and #$00FF
  rtl

EquipOKY:                ; the shop: party place Y, item $0A06
  phx
  tyx
  lda $7E0A7B,x
  plx
  jsl HeroOfSlot
  jsl CanEquipH
  rtl

LearnOKY:                ; the spell shop: party place Y, spell $0A0B. Z set when it can't
  phx
  tyx
  lda $7E0A7B,x
  plx
  jsl HeroOfSlot
  jsl CanLearnH
  cmp #$00
  rtl

LearnOK22:               ; LearnSpell: slot $22, spell $0A0B. X = $22, Z set when it can't
  ldx $22
  txa
  jsl HeroOfSlot
  jsl CanLearnH
  ldx $22
  cmp #$00
  rtl

; ---- actors
ActorReal:               ; A = an actor id: 7-9 (a new hero) -> its slot, or $0F (no actor) when it has none
  cmp #$07
  bcc ArOut
  cmp #$0A
  bcs ArOut
  phx
  php
  sep #$30
  ldx #$06
ArL:
  cmp W_SLOT,x
  beq ArHit
  dex
  bpl ArL
  lda #$0F
  bra ArDone
ArHit:
  txa
ArDone:
  plp
  plx
ArOut:
  rtl

FindShown2:              ; $80:BF6F with actor ids 7-9 turned into slots
  jsl ActorReal
  sta $54
  ldx #$0000
FsL:
  lda $0622,x
  and #$04
  bne FsN
  lda $05FA,x
  cmp $54
  beq FsHit
FsN:
  inx
  cpx #$0028
  bne FsL
  sec
  rtl
FsHit:
  stx $A7
  jsl $8482D5
  clc
  rtl

Find2:                   ; $80:BF92 the same
  jsl ActorReal
  ldx #$0000
FdL:
  cmp $05FA,x
  beq FdHit
  inx
  cpx #$0028
  bne FdL
  sec
  rtl
FdHit:
  stx $A7
  jsl $8482D5
  clc
  rtl

; ---------------------------------------------------------------- tables
BitTab:
  db $01,$02,$04,$08,$10,$20,$40,$80
SlotBlockTab:
  dw $0BAD,$0C6B,$0D29,$0DE7,$0EA5,$0F63,$1021
PtrGrowth:
  dl GrowthX
PtrStart:
  dl StartX

; ---------------------------------------------------------------- the new heroes (7, 8, 9): Lufia Forge fills these
HeroData:
  db $4C,$46,$4E,$48     ; "LFNH"
Count:
  db $00                 ; how many new heroes (0-3)
PalX:
  db $00,$00,$00         ; sprite palette choice (0 / 1, as $97:B411)
StyleX:
  db $00,$00,$00         ; the hero (0-6) whose swing / cast animations and EXP curve it uses
MapSprX:
  db $00,$00,$00         ; map sprite
SheetX:
  db $00,$00,$00,$00,$00,$00,$00,$00,$00   ; battle / menu sprite sheet (long address, as $8E:E5C2)
LookX:
  db $00,$00,$00         ; the game's hero (0-6) shown for it where only their sprites are loaded (file screen)
GrowthX:
  fill 336               ; 3 x $70, as $97:B62C
StartX:
  fill 42                ; 3 x 14, as $97:B93C
RecX:
  fill 192               ; 3 x 64: the new-game record (as $85:B2B0, with the name)
EquipExt:
  fill 512               ; per item: bit h-7 = new hero h can equip it
LearnExt:
  fill 256               ; per spell: bit h-7 = new hero h can learn it
HeroDataEnd:

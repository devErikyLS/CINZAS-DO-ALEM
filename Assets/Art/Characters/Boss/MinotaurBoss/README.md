# Minotaur Boss - Asset Unity (2D)

## Instalar
1. Os assets ficam em `Assets/Art/Characters/Boss/MinotaurBoss/`.
2. O Editor configura as folhas em 64 pixels por unidade, fatia os sprites e gera os clips, o Animator e o prefab.
3. Arraste `Prefabs/MinotaurBoss.prefab` para a cena. Para reconstruir os assets, use **Tools > Minotaur Boss > Build Clips, Animator and Prefab**.

## Importação (aplicada automaticamente)
| Item | Valor |
|---|---|
| Texture Type / Sprite Mode | Sprite (2D and UI) / **Multiple** |
| Pixels Per Unit | **64** (boss ≈ 4 unidades de altura) |
| Filter Mode | **Point (no filter)** |
| Compression | **None** |
| Mip Maps / Wrap | desligado / Clamp |
| Max Size | **8192** (Walk tem 4608 px de largura) |
| Mesh Type | Full Rect |
| Recorte | **Grid By Cell Size 576 x 416**, 1 linha, Padding/Offset 0 |
| Pivot | **Bottom Center** (0.5, 0) — igual em todos os quadros |

## Estrutura
```
MinotaurBoss/
├─ Art/
│  ├─ Sprites/   MinotaurBoss_Idle|Walk|HammerAttack|Charge|MagicCast|Death.png   (sprites: MinotaurBoss_<Nome>_0..N)
│  └─ Reference/ MinotaurBoss_Reference.png
├─ Animations/Clips/  MinotaurBoss_Idle|Walk|AttackHammer|AttackCharge|CastMagic|Death.anim   (gerados)
├─ Animator/     MinotaurBoss.controller   (gerado)
├─ Prefabs/      MinotaurBoss.prefab       (gerado)
└─ Editor/       MinotaurBossSetup.cs
```

## Animator
Parâmetros: `IsMoving` (bool), `IsDead` (bool), `Attack`, `Charge`, `Cast` (triggers).
Idle⇄Walk por `IsMoving`. Any State → AttackHammer / AttackCharge / CastMagic por trigger, voltando ao Idle ao terminar. Any State → Death por `IsDead`.

FPS/loop usados: Idle 8 (loop), Walk 10 (loop), AttackHammer 10, AttackCharge 12, CastMagic 8, Death 6 (sem loop, segura o último quadro).

## Prefab
- Raiz `MinotaurBoss` com **Scale (1,1,1)**.
- `Rigidbody2D`, cápsula de colisão, `Vida` com 400 pontos e `MinotaurBossController` na raiz.
- `Visual` = SpriteRenderer + Animator (único objeto afetado pela arte).
- `Hurtbox` e `Hitbox_Hammer` (desligado) = BoxCollider2D separados do tamanho visual do quadro. Valores iniciais; ajuste no Inspector.
- Os sprites olham para a **ESQUERDA**. Para virar, use `SpriteRenderer.flipX` (não use escala negativa na raiz).
- O controlador procura o alvo pela tag `Player`; o jogador deve ter um collider e um componente que implemente `IDamageable`. Os ataques físicos acertam apenas no chão, então o pulo pode evitá-los.
- A IA aproxima-se do jogador, alterna o golpe e a investida e conjura a chuva de magia a cada terceiro ataque. As áreas da magia aparecem no chão antes dos impactos.

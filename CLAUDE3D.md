# 프로젝트: 탑다운 3D 던전 크롤러

## 개요

Unity 6 (URP/3D) 기반 탑다운 시점 3D 던전 크롤러. 플레이어가 3D 공간에서 캐릭터를 움직이며 던전을 탐험한다. 카메라는 위에서 내려다보는 탑다운, 또는 약간 기울어진 각도. 스토리는 게임 시스템이 갖춰진 뒤 점진적으로 추가될 예정.

> **개발 철학: 확장성 > 기능 완성도**
> 지금 만드는 모든 시스템은 *"나중에 새로운 요소를 붙일 때 기존 코드를 건드리지 않고 추가만으로 가능"* 해야 한다.

---

## 핵심 설계 원칙

### 1. OCP (개방-폐쇄 원칙)
새 스탯, 새 아이템 효과, 새 시스템(강화 주문서/스킬/스토리/룬 효과 등)이 추가되어도 기존 코드는 거의 수정하지 않고 **추가만으로** 동작해야 한다.

### 2. 모디파이어 단일 통로 원칙 ★ 가장 중요
모든 외부 효과(장비, 악세서리, 룬, 버프/디버프, 레벨업, 패시브 등)는 **오직 `StatModifier`를 추가/제거하는 방식으로만** 캐릭터 스탯에 영향을 준다. 스탯 계산 로직은 절대 외부 시스템에 따라 분기하지 않는다.

### 3. 데이터-동작 분리
- **데이터**: ScriptableObject (`ItemDefinition`, `StatType` 정의 등)
- **런타임 상태**: 일반 C# 클래스 (`ItemInstance` 등)
- **동작/실행**: MonoBehaviour 또는 순수 C# 클래스

### 4. 이벤트 기반 통신
컴포넌트 간 직접 참조보다 `event Action<>` / 인터페이스를 우선 사용한다. UI, 사운드, 이펙트 같은 부가 시스템이 핵심 로직에 침범하지 않게 한다.

### 5. ItemInstance는 변형 가능해야 한다
같은 `ItemDefinition`에서 만들어진 아이템이라도 런타임에 각자 다른 모디파이어를 가질 수 있어야 한다.
→ 강화 주문서, 인챈트, 랜덤 옵션 같은 시스템이 나중에 자연스럽게 붙을 수 있다.

---

## 시스템 구조

### 능력치 (Stats)
- **기본 스탯**: 힘(Strength), 민첩(Dexterity), 지능(Intelligence)
- **파생/기타 스탯**: 공격력, 공격속도, 방어력, 최대 HP/MP, 이동속도 등 — 모두 같은 시스템 내에서 처리
- `Stat` = `BaseValue` + `List<StatModifier>` → `FinalValue` 계산
- **모디파이어 종류**: `Flat`, `PercentAdd`, `PercentMult`
- **계산 순서**: Flat → PercentAdd 합산 → PercentMult 곱연산

### 아이템 / 장비
- **분류**: 장비(무기/방어구), 악세서리, 룬 — 슬롯은 enum이되 추가가 쉬워야 함
- `ItemDefinition` (SO): 원본 데이터 + 기본 모디파이어 리스트
- `ItemInstance` (런타임): 자신만의 `List<StatModifier>` 보유 (변형 가능)
- 장착 시 모든 모디파이어가 `CharacterStats`에 추가, 해제 시 정확히 제거
- 모디파이어에는 `source` 참조를 두어 어디서 온 효과인지 추적 가능하게

### 맵 & 이동
- **맵 구성**: 바닥/벽 프리팹을 조합하는 모듈러 구조 또는 ProBuilder로 레벨 제작. 추후 절차적 생성으로 확장 가능하게 설계
- **레이어 분리**: `Ground`(이동 가능 영역) / `Walls`(이동 불가) — 충돌 처리와 NavMesh 베이크에 활용
- **벽 충돌**: 벽 프리팹에 BoxCollider 또는 MeshCollider, 정적 환경은 Static 플래그
- **플레이어 물리**: `Rigidbody` (Dynamic) + `CapsuleCollider`. `useGravity = false` 또는 중력 사용 시 바닥과의 접지만 처리. 이동은 XZ 평면 기준
- **카메라**: 탑다운(Y축 위에서 아래) 또는 약간 기울어진 각도. Cinemachine 사용 권장
- **회전**: 마우스 방향 또는 이동 방향에 따라 Y축(Yaw)만 회전. 피치/롤은 고정
- **이동 속도**: 반드시 `CharacterStats`의 `MoveSpeed` 스탯에서 가져온다 (하드코딩 금지)
- **적 AI 이동**: NavMeshAgent 또는 직접 이동 로직 중 선택 — 어떤 방식이든 속도는 스탯 시스템에서 가져옴

---

## 폴더 구조

```
Assets/Scripts/
├── Core/         (이벤트, 공용 유틸)
├── Stats/        (StatType, Stat, StatModifier, CharacterStats)
├── Items/        (ItemDefinition, ItemInstance, Equipment, Inventory)
├── Player/       (PlayerController)
└── Map/

Assets/ScriptableObjects/
├── Items/
└── Stats/

Assets/Prefabs/
├── Map/          (바닥, 벽, 문 등 모듈러 프리팹)
├── Characters/
└── Items/
```

---

## 작업 시 지켜줄 것

1. **작업 시작 전**: 현재 씬, 설치된 패키지, 기존 스크립트를 먼저 확인하고 충돌 여부를 알려줄 것.
2. **계획 먼저, 코드 나중**: 큰 변경은 짧게 계획을 보여주고 승인 후 진행.
3. **단계별로 끊기**: 한 번에 너무 많이 하지 말고, 단계마다 동작 확인이 가능하게.
4. **설계 원칙과 충돌하는 요청을 받으면**: 그대로 따르지 말고 충돌 지점을 먼저 지적할 것.
5. **하드코딩 지양**: 스탯값, 아이템 효과, 이동속도 등은 데이터(SO)나 스탯 시스템에서 가져온다.
6. **새 기능 추가 시 자문**: *"이걸 모디파이어 시스템으로 표현 가능한가?"* 를 먼저 검토.
7. **2D/3D 혼동 주의**: `Rigidbody2D`, `Collider2D`, `Physics2D.OverlapCircle`, `Vector2` 같은 2D API를 쓰지 않는다. 3D API(`Rigidbody`, `Collider`, `Physics.OverlapSphere`, `Vector3`)만 사용.

---

## 현재 진행 상황

- [x] 폴더 구조 셋업
- [x] Stats 시스템
- [ ] 3D 맵 + 플레이어 이동 (모듈러 프리팹 또는 ProBuilder, Rigidbody 기반)
- [x] Item/Equipment 시스템
- [x] 데모 검증 (AttackPower 0 → 10 → 0 확인)
- [x] 인벤토리 UI (I키 토글, 장착/해제)
- [ ] 근접 공격 (Space키, `OverlapSphere` 히트박스, AttackPower 스탯 기반)
- [x] 스탯창 (C키 토글, 장착 장비 + 전투 능력치, 기본값/보너스 구분 표시)
- [ ] 적 AI (플레이어 감지/추적, NavMeshAgent 또는 Rigidbody 기반)
- [x] 플레이어 HP + 피격 (`EnemyAttack`, `PlayerHealth`, `IDamageable`)

---

## 부록: 2D → 3D 마이그레이션 메모

기존 2D 구현 중 다시 손봐야 하는 부분:

| 영역 | 기존 (2D) | 변경 (3D) |
|---|---|---|
| 이동/물리 | `Rigidbody2D`, `Collider2D`, `Vector2` | `Rigidbody`, 3D Collider, `Vector3` (XZ 평면) |
| 맵 | Tilemap + Composite Collider 2D | 모듈러 프리팹 또는 ProBuilder + 3D Collider |
| 공격 판정 | `Physics2D.OverlapCircle` | `Physics.OverlapSphere` |
| 적 AI | Dynamic Rigidbody2D 추격 | NavMeshAgent 또는 3D Rigidbody 추격 |
| 카메라 | 2D Orthographic | 탑다운 Perspective/Orthographic (각도 결정 필요) |

스탯 시스템, 아이템/장비, 인벤토리/스탯 UI, HP/피격 로직은 엔진 차원 의존성이 적어 거의 그대로 재사용 가능.
# Crawler 3D — 프로젝트 가이드

## 게임 비전

**POE2 스타일 탑다운 3D 액션 RPG.**

- 넓은 월드 맵이 있고, 그 안에 여러 **사냥 구역(Zone)**이 존재.
- 각 Zone은 독립된 던전/아레나/야외 사냥터로 구성됨.
- 스토리는 Act 구조로 점진적으로 추가 예정 (Act 1 → 보스 → Act 2 …).
- 플레이어는 스킬 트리로 빌드를 설계하고, 장비 모디파이어로 스탯을 강화함.

---

## 월드 구조 (목표)

```
월드 맵
├── Act 1: [지역명]
│   ├── Zone A — 사냥터 (일반 몬스터)
│   ├── Zone B — 사냥터 (엘리트 몬스터)
│   └── Dungeon — 보스방
├── Act 2: ...
└── ...
```

현재는 단일 아레나 씬(`SampleScene`)으로 웨이브 전투를 구현 중.
월드 맵 구조는 핵심 시스템이 안정화된 뒤 붙인다.

---

## 핵심 설계 원칙

### 모디파이어 단일 통로 ★ 가장 중요
모든 외부 효과(장비, 룬, 버프/디버프, 레벨업, 패시브 스킬 등)는 **오직 `StatModifier` 추가/제거로만** 스탯에 영향을 준다. 스탯 계산 로직에 분기 없음.

- 계산 순서: `Flat` → `PercentAdd` 합산 → `PercentMult` 곱연산
- 모디파이어에는 `source` 참조를 두어 출처 추적 가능하게

### OCP (개방-폐쇄)
새 스탯, 새 스킬, 새 아이템 효과는 **추가만으로** 동작해야 한다. 기존 코드 수정 최소화.

### 데이터-동작 분리
- 데이터: `ScriptableObject` (`ItemDefinition`, `StatType` 등)
- 런타임 상태: 일반 C# 클래스 (`ItemInstance` 등)
- 동작: `MonoBehaviour` 또는 순수 C#

### 3D API만 사용
`Rigidbody2D`, `Collider2D`, `Physics2D`, `Vector2` 같은 2D API 절대 사용 금지.
`Rigidbody`, 3D Collider, `Physics.OverlapSphere`, `Vector3`(XZ 평면 이동) 사용.

---

## 현재 구현 상태

씬: `SampleScene` (게임), `MainManu` (메뉴)

**완성된 시스템**
- 플레이어: 이동/대시/넉백, 3스킬(Space/Q/E)+차지, HP/무적/실드/슬로모션
- 적: EnemyAI(보스 3페이즈), RangedEnemyAI(유도탄), BomberAI(미스폰), EnemyHitbox(RightHand 스윕)
- 웨이브: EnemySpawner(5웨이브+엔드리스), GameManager(게임오버/클리어)
- 스킬 트리: Tab키 방사형 33노드, StatType 기반 모디파이어 적용
- 아이템: 7종 픽업, 자동 스폰, 자석 당김
- UI/오디오: HUD, 미니맵, 업적(30+), 점수/콤보, AudioManager(클립 미연결)

**즉시 수정 필요**
- AudioClip / enemyPrefab / spawnPoints Inspector 미연결

자세한 진행 현황은 `PROGRESS.md` 참고.

---

## 작업 규칙

1. **확인 없이 바로 실행** — 모든 파일 수정, 코드 생성, 명령 실행은 허락을 구하지 않고 바로 한다.
2. **하드코딩 금지** — 스탯값, 이동속도, 데미지는 반드시 스탯 시스템 또는 SO에서 가져온다.
3. **주석 최소화** — WHY가 명확하지 않으면 쓰지 않는다. WHAT 설명 주석 금지.
4. **새 기능 추가 전 자문** — "이걸 모디파이어로 표현 가능한가?" 먼저 검토.
5. **설계 원칙 충돌 시** — 그대로 따르지 말고 충돌 지점을 먼저 지적한다.

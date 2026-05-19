# Crawler 3D — 개발 진척도

> 마지막 업데이트: 2026-05-17  
> 엔진: Unity | 씬: SampleScene (게임), MainManu (메뉴)

---

## 현재 완성도: 약 85%

핵심 게임플레이 루프 완성. 적 5종 + 보스 3페이즈, 7종 아이템, 30+개 업적, 점수/콤보/레벨업 시스템 구현 완료.  
남은 작업: BomberAI 스폰 연결, 오디오 에셋 연결, 레벨업 스킬 선택 UI 등 콘텐츠 확장.

---

## 완료된 시스템

### 플레이어
- [x] **PlayerController** — WASD 이동, Shift 대시(무적 0.18s + 고스트 트레일), 넉백, 발 먼지, 속도 부스트 오라
- [x] **PlayerAttack** — 기본 공격(Space), 차지 공격(0.65s 홀드, 3배 데미지), 회오리(Q·5m·5s CD), 지진 슬램(E·4.5m·8s CD), 크리티컬(20%·×2배), 공격 부스트 버프
- [x] **PlayerHealth** — 무적 프레임(0.6s), 자연 회복(8초마다 +1), 보너스 회복 오브(2초마다 +3), 실드(일시 무적), 사망 슬로모션(0.07×)
- [x] **PlayerProgression** — 5킬마다 레벨업(ATK+5, HP+15, SPD+0.3), XP 크리스탈 아이템으로 즉시 레벨업
- [x] **PlayerHUD** — HP바, XP바, 스킬 쿨다운 아이콘(Shift/Q/E), 차지바, 콤보 카운터, 방향 피격 표시(4방향), 보스 경고, 버프 타이머, 저체력 빨간 펄스

### 적
- [x] **EnemyAI** — Idle/Patrol/Chase/Attack/Dead 상태 머신, NavMesh, 플랭킹, 스태거, 베르세르커 돌진, 보스 Phase2(HP50%)/Phase3(HP25%)
- [x] **EnemyHealth** — 피격 플래시, HP 25% 엔레이지(`SendMessage("OnLowHealth")`), 사망 버스트 VFX, 아이템 드롭(40% 일반, 8% 특수), 보스 사망 시 4종 루트 보장
- [x] **EnemyHitbox** — RightHand 본 실제 위치 기반 스윕 히트박스, LineRenderer 시각화, 디버그 오버레이
- [x] **EnemyHealthBar** — 적 머리 위 체력바 (피격 시 표시)
- [x] **RangedEnemyAI** — 조준 레이저 경고(0.45s), 예측 사격(Wave5+), 버스트(Wave4+), 유도탄(Wave6+·35%), 측면 이동
- [x] **BomberAI** — 근접 시 폭발, 거리별 펄스 색상 변화 (⚠ 스폰 미연결)
- [x] **BossHealthUI** — 보스 전용 화면 상단 체력 UI

### 웨이브 & 게임 루프
- [x] **EnemySpawner** — 5웨이브(기본), Normal/Heavy/Ranged/Berserker/Boss/Minion 스폰, 스폰 경고 링, 엔드리스 모드(5웨이브마다 보스), 3초 카운트다운(3-2-1-FIGHT)
- [x] **GameManager** — 웨이브 알림 텍스트(보스파 별도), 게임오버/클리어 UI, 베스트 스코어/웨이브/킬 저장, 사인 원인 표시, 웨이브 클리어 포션 스폰
- [x] **GameSettings** — Easy/Normal/Hard 난이도(적 HP/DMG ×0.7~1.4, 적 수 ±), 엔드리스 모드, PlayerPrefs 저장

### 점수 & 업적
- [x] **ScoreManager** — 킬당 100점, 콤보 배율(×1.5@5콤보·×2.0@10콤보), 킬 스트릭(2.5s 이내 DOUBLE/TRIPLE/ULTRA), 글로벌 2× 배율, 히트스탑, 웨이브 보너스
- [x] **AchievementManager** — 30+ 업적 (FirstBlood, TenKills/25/50, Rampage, Veteran5/10, SpeedDemon, Guardian, Berserker, Survivor, Undying, Untouchable, CritMaster, ComboKing/Master, LegendSlayer, BerserkerDown, Scorer5k/15k 등)

### 아이템
- [x] **ItemPickup** — HealthPotion, ScoreMultiplier, SpeedBoost, AttackBoost, ShieldBurst, XpCrystal, RegenOrb (7종), 자석 당김(5m), 발광 포인트 조명
- [x] **ItemSpawner** — 18초 간격 자동 스폰, 포션 최대 3개 유지, 웨이브 조건별 특수 아이템 스폰

### UI & 오디오
- [x] **AudioManager** — BGM 루프, SFX 슬롯(공격/피격/사망/스폰/크리/레벨업/스트릭), 랜덤 피치 변조 (⚠ 클립 연결 필요)
- [x] **MainMenuManager** — 타이틀, 난이도 3종, 엔드리스 토글, BGM 뮤트, 베스트 스탯 표시
- [x] **PauseManager** — 일시정지
- [x] **MinimapUI** — 우하단 미니맵, 적(타입별 색상)/아이템 도트, 플레이어 중심

### 환경 & VFX
- [x] **DungeonDecorator** — 기둥(점 조명 포함)/배럴/횃불/룬/뼈 자동 생성, 아레나 둘레 횃불 8개
- [x] **CameraFollow / CameraShake** — 플레이어 추적, 타격/폭발 진동
- [x] **FloatingText / DeathRingFX / WaveEndVFX / ConfettiDot / FlameFlicker** — 부유 텍스트, 링 VFX, 컨페티, 불꽃 깜빡임
- [x] **ArenaGuard** — 경기장 경계 도달 시 경고 + 업적

---

## 미구현 / 할 일

### 버그 & 연결 누락 (즉시 수정 필요)
- [ ] **BomberAI 스폰 미연결** — `BomberAI.cs`는 완성됐지만 `EnemySpawner`에 `SpawnBomber()` 없음, 게임에서 Bomber가 전혀 등장하지 않음
- [ ] **AudioManager 클립 미연결** — 모든 `AudioClip` 필드가 Inspector에서 null, SFX 전혀 미재생
- [ ] **EnemySpawner.enemyPrefab / spawnPoints 미연결** — Inspector에서 연결 안 되면 스폰 불가
- [ ] **EnemyHealth.dropPrefab 미연결** — null이면 일반 드롭이 나오지 않음 (특수 드롭은 코드 직접 생성이므로 무관)
- [ ] **씬 이름 오타** — 코드 전체 `"MainManu"` 사용 중, 실제 씬 파일명과 일치 여부 확인 필요

### 콘텐츠 확장
- [ ] **레벨업 스킬 선택 UI** — 현재 레벨업 시 고정 스탯 증가만, "3가지 중 1개 선택" 업그레이드 화면 없음
- [ ] **상점 / 웨이브 사이 구매** — 웨이브 클리어 후 체력/스킬 구매 화면 없음
- [ ] **추가 스킬** — 현재 3가지(Space/Q/E), 추가 스킬 슬롯 없음
- [ ] **다중 레벨 / 맵** — 단일 아레나만 존재, 2번째 던전/타일맵 없음
- [ ] **로컬 베스트 10위 리더보드** — 현재 단일 베스트 1개만 저장

### 품질 / 폴리시
- [ ] **플레이어 3D 모델** — Animator 사용 중, Mixamo 등 실제 에셋 연결 여부 불명
- [ ] **NavMesh 베이크** — 씬에서 실제 NavMesh 설정 필요 (없으면 적 이동 불가)
- [ ] **보스 히트박스 파인튜닝** — `sweepStartAngle/EndAngle`, `fistHitRadius` 값 정제
- [ ] **인게임 설정 화면** — 음량/해상도 옵션 없음
- [ ] **씬 전환 연출** — 페이드인/아웃 없이 즉시 전환
- [ ] **레거시 UI** — `UnityEngine.UI.Text` 전체 사용 중, TMP 전환 고려

---

## 다음 우선순위

| 순서 | 작업 | 이유 |
|------|------|------|
| 1 | BomberAI를 EnemySpawner에 연결 | Wave 3~4 구간 추가해 전투 다양성 확보 |
| 2 | AudioClip / enemyPrefab / spawnPoints Inspector 연결 | 게임 실행 최소 조건 |
| 3 | 씬 이름 오타 통일 | 메뉴→게임 전환 버그 방지 |
| 4 | 레벨업 스킬 선택 UI | 가장 게임플레이 임팩트 큰 콘텐츠 확장 |
| 5 | 로컬 베스트 10위 리더보드 | 리플레이 동기 부여 |

---

## 스크립트 현황

| 파일 | 상태 | 비고 |
|------|------|------|
| PlayerController.cs | ✅ | 이동, 대시, 넉백 |
| PlayerAttack.cs | ✅ | 3스킬 + 차지 공격 |
| PlayerHealth.cs | ✅ | 무적, 회복, 실드, 사망 슬로모션 |
| PlayerProgression.cs | ✅ | 레벨업 |
| PlayerHUD.cs | ✅ | 전체 HUD |
| EnemyAI.cs | ✅ | 보스 3페이즈 포함 |
| EnemyHealth.cs | ✅ | 드롭 로직 포함 |
| EnemyHitbox.cs | ✅ | 스윕 히트박스 |
| EnemyHealthBar.cs | ✅ | |
| EnemySpawner.cs | ⚠️ | BomberAI 스폰 누락 |
| RangedEnemyAI.cs | ✅ | |
| BomberAI.cs | ⚠️ | 코드 완성, 스폰 연결 필요 |
| BossHealthUI.cs | ✅ | |
| EnemyProjectile.cs | ✅ | 유도탄 포함 |
| ScoreManager.cs | ✅ | |
| AchievementManager.cs | ✅ | |
| GameManager.cs | ✅ | |
| GameSettings.cs | ✅ | |
| AudioManager.cs | ⚠️ | 슬롯 있음, 클립 연결 필요 |
| MainMenuManager.cs | ⚠️ | 씬 이름 오타 확인 필요 |
| PauseManager.cs | ✅ | |
| ItemPickup.cs | ✅ | 7종 |
| ItemSpawner.cs | ✅ | |
| MinimapUI.cs | ✅ | |
| DungeonDecorator.cs | ✅ | |
| CameraFollow.cs | ✅ | |
| CameraShake.cs | ✅ | |
| FloatingText.cs | ✅ | |
| DeathRingFX.cs | ✅ | |
| WaveEndVFX.cs | ✅ | |
| ConfettiDot.cs | ✅ | |
| FlameFlicker.cs | ✅ | |
| ArenaGuard.cs | ✅ | |

---

| 날짜 | 주요 작업 |
|------|-----------|
| 2026-05-12 | 프로젝트 초기 설정, MainMenuManager/GameManager/EnemyHitbox/EnemyAI 구현 |
| 2026-05-13~14 | EnemyAI 히트박스 시스템 집중 개발 (RightHand 본 기반 스윕, 디버그 오버레이) |
| 2026-05-17 | 전체 시스템 확장: ScoreManager(콤보/스트릭), AchievementManager(30+개), PlayerProgression(레벨업), EnemySpawner(Heavy/Ranged/Berserker/Boss/Minion), RangedEnemyAI(예측사격/유도탄), BomberAI, ItemPickup(7종), ItemSpawner, MinimapUI, DungeonDecorator, AudioManager, PauseManager, BossHealthUI, WaveEndVFX, ArenaGuard, CameraShake 등 대규모 기능 추가 |
| 2026-05-19 | SkillNodeData.cs 수정 | SkillNodeData.cs |
| 2026-05-19 | PlayerProgression.cs 수정 | PlayerProgression.cs |
| 2026-05-19 | PlayerProgression.cs 수정 | PlayerProgression.cs |
| 2026-05-19 | PlayerProgression.cs 수정 | PlayerProgression.cs |
| 2026-05-19 | PlayerAttack.cs 수정 | PlayerAttack.cs |
| 2026-05-19 | PlayerHealth.cs 수정 | PlayerHealth.cs |
| 2026-05-19 | PlayerHealth.cs 수정 | PlayerHealth.cs |
| 2026-05-19 | PlayerController.cs 수정 | PlayerController.cs |
| 2026-05-19 | PlayerController.cs 수정 | PlayerController.cs |
| 2026-05-19 | PlayerAttack.cs 수정 | PlayerAttack.cs |
| 2026-05-19 | PlayerHealth.cs 수정 | PlayerHealth.cs |
| 2026-05-19 | PlayerController.cs 수정 | PlayerController.cs |
| 2026-05-19 | PlayerController.cs 수정 | PlayerController.cs |
| 2026-05-19 | PlayerAttack.cs 수정 | PlayerAttack.cs |
| 2026-05-19 | PlayerAttack.cs 수정 | PlayerAttack.cs |
| 2026-05-19 | PlayerAttack.cs 수정 | PlayerAttack.cs |
| 2026-05-19 | ItemPickup.cs 수정 | ItemPickup.cs |
| 2026-05-19 | AudioManager.cs 수정 | AudioManager.cs |
| 2026-05-19 | AudioManager.cs 수정 | AudioManager.cs |
| 2026-05-19 | BomberAI.cs 수정 | BomberAI.cs |
| 2026-05-19 | EnemySpawner.cs 수정 | EnemySpawner.cs |
| 2026-05-19 | EnemySpawner.cs 수정 | EnemySpawner.cs |
| 2026-05-19 | EnemySpawner.cs 수정 | EnemySpawner.cs |
| 2026-05-19 | PlayerProgression.cs 수정 | PlayerProgression.cs |
| 2026-05-19 | PlayerProgression.cs 수정 | PlayerProgression.cs |
| 2026-05-19 | PlayerAttack.cs 수정 | PlayerAttack.cs |
| 2026-05-19 | SkillNodeData.cs 수정 | SkillNodeData.cs |
| 2026-05-19 | PauseManager.cs 수정 | PauseManager.cs |
| 2026-05-19 | PauseManager.cs 수정 | PauseManager.cs |
| 2026-05-19 | AchievementManager.cs 수정 | AchievementManager.cs |
| 2026-05-19 | AchievementManager.cs 수정 | AchievementManager.cs |
| 2026-05-19 | RangedEnemyAI.cs 수정 | RangedEnemyAI.cs |
| 2026-05-19 | BomberAI.cs 수정 | BomberAI.cs |
| 2026-05-19 | BomberAI.cs 수정 | BomberAI.cs |
| 2026-05-19 | MinimapUI.cs 수정 | MinimapUI.cs |
| 2026-05-19 | EnemyHealthBar.cs 수정 | EnemyHealthBar.cs |
| 2026-05-19 | EnemyHealthBar.cs 수정 | EnemyHealthBar.cs |
| 2026-05-19 | PlayerAttack.cs 수정 | PlayerAttack.cs |
| 2026-05-19 | PlayerAttack.cs 수정 | PlayerAttack.cs |

*마지막 업데이트: 2026-05-19*

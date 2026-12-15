# panda-teleop-lab 인수인계 문서

> 작성: 2026-12-15, Claude Code (Opus 5.5)
> 근거: 이 저장소의 코드·씬·설정 파일, `README.md`, `CLAUDE.md`, `docs/` 문서, git 커밋 24개, Claude 메모리, ai-lab-unity의 `docs/personalDocs/curriculum.md` "진도 기록"(수업 22까지)
> 표시 규칙: 확인되지 않은 것은 **[확인 필요]**, Claude가 제안만 한 것은 **[제안·미적용]** 또는 **[제안·미검증]**, 문서에 계획만 있는 것은 **[기획·미구현]**
> 검토: 2026-12-15 오후, 코드 10개·`SampleScene.unity`·설정 JSON 3개·커밋 메시지와 한 줄씩 대조해 고침 (`ReachTest` 오브젝트 상태, 처짐 수치, 5.9 mm 가설, 참고 레포 파일 위치)

---

## 0. 요약

| 항목 | 내용 |
|---|---|
| 한 줄 요약 | VR·키보드로 로봇팔(Franka Panda) 시연 데이터를 모으고, 그 시연을 늘려(시연 증강) 학습 데이터를 만드는 Unity 시뮬레이터. 결과물은 "재 보니 이렇더라"는 숫자 표 |
| 현재 완성도 | **약 20%** (README 단계 1~6 기준, Claude 추정). 1단계 끝, 2단계 중 DLS IK(위치+방향)·키보드 조종 끝, VR 미착수. 3단계의 그리퍼는 일부 시작 |
| 지금 바로 할 일 1가지 | **방향을 넣은 뒤 생긴 IK 위치 오차 약 5.9 mm의 원인 재기** (아래 9장 1번). 시작 파일: `unity/panda-teleop-lab/Assets/Scripts/ReachTest.cs` |

> ⚠️ 씬을 열고 바로 Play하면 **키보드 조종이 안 된다.** `GripTeset` 오브젝트의 `GripTest`가 켜져 있어 `GoalKeyboard`를 끄고 자동 쥐기 실험을 돌린다. 키보드로 조종하려면 `GripTeset` 오브젝트를 끄고 Play (10장 참고).

---

## 1. 프로젝트 개요

### 목표
- 로봇 시뮬레이션·합성 데이터 엔지니어 취업용 포트폴리오. GitHub 공개 저장소 `Gryphon34/panda-teleop-lab`
- "만들었다"가 아니라 **잰 숫자 표**가 결과물 (`README.md` 단계별 "잴 숫자" 열)
- **일정·마감 없음** (2026-12-09에 6주 일정 폐기). 범위를 줄이지 않고 기능·프로젝트를 넓히는 방향

### 장르 / 핵심 "재미" 요소
게임이 아니라 실험 도구다. 핵심 체험(`docs/production-plan.md` 1-2):
> 사람이 한 번 보여 준 블록 옮기기를 Panda 10대가 블록 자리를 바꿔 가며 따라 하고, 성공한 것만 수백 개의 새 시연으로 쌓인다.

- **시연 증강**: 사람 시연은 비싸다. 몇 개만 넣고, 조건(블록 위치·방향)을 바꿔 물리로 다시 실행해 성공한 것만 저장하면 학습 데이터가 늘어난다 (MimicGen 계열 아이디어)

### 플랫폼·버전
| 항목 | 값 | 근거 |
|---|---|---|
| Unity | **6000.3.15f1** (Unity 6.3) | `ProjectSettings/ProjectVersion.txt` |
| 렌더 파이프라인 | URP 17.3.0 | `Packages/manifest.json` |
| 대상 플랫폼 | Windows PC 에디터 실행. VR은 Meta Quest 3 (Link 연결 예정) | README, curriculum. 빌드 대상 설정 **[확인 필요]** |
| 입력 | 새 Input System만 켜짐 (`activeInputHandler: 1`) | `ProjectSettings.asset` |
| 물리 | Fixed Timestep 0.02초(50 Hz), 중력 −9.81 | `TimeManager.asset`, `DynamicsManager.asset` |
| PC | RTX 3060 Ti 8GB | Claude 메모리 (curriculum 기준) |

### 패키지 / 에셋
| 이름 | 용도 |
|---|---|
| `com.unity.robotics.urdf-importer` v0.5.2 (GitHub URL) | Panda URDF를 `ArticulationBody` 계층으로 가져옴. **git이 설치돼 있어야 패키지를 받는다** |
| `com.unity.inputsystem` 1.19.0 | 키보드 입력 (`SimpleInput` 경유) |
| `com.unity.render-pipelines.universal` 17.3.0 | URP |
| Franka Panda 모델 (`Assets/Robots/FrankaPanda/`) | `franka_description` 원본, `LICENSE`·`NOTICE` 포함 (Apache-2.0, franka_ros, Copyright 2023 Franka Robotics GmbH). 출처 URL을 `docs/`에 적는 일은 아직 안 됨 **[확인 필요]** |
| XR 패키지 (OpenXR, XR Interaction Toolkit) | **아직 설치 안 됨.** VR 시작할 때 설치 |

---

## 2. 폴더 구조

```
panda-teleop-lab/                     ← git 저장소 루트 (main에 직접 커밋, 한국어 메시지)
├── CLAUDE.md                         AI 작업 지침 (방식 B, 기술 규칙 5개)
├── README.md                         프로젝트 소개 + 단계 1~9 계획표
├── docs/
│   ├── production-plan.md            처음 기획서 (주차 일정은 폐기, 내용은 참고)
│   ├── smart-factory-plan.md         작업 셀 10대, 성공 판정, 흔들 변수 세부
│   ├── style.md                      코드 스타일 규칙 9개 (각 규칙에 "왜")
│   ├── failures.md                   Claude가 틀린 기록 5건
│   ├── study-book.html               배운 개념·공식 12장 정리 (브라우저로 열기)
│   └── handover.md                   ← 이 문서
├── data/                             기록 데이터 (.gitignore, 아직 없음)
└── unity/panda-teleop-lab/           Unity 프로젝트 (Unity Hub에서 이 폴더를 연다)
    ├── Assets/
    │   ├── Scenes/SampleScene.unity  유일한 씬
    │   ├── Scripts/                  내 코드 전부 (4장)
    │   │   └── Util/SimpleInput.cs   학원 수업 코드에서 가져온 입력 래퍼
    │   ├── StreamingAssets/          실험 설정 JSON 3개 (빌드 후에도 그대로 읽힘)
    │   ├── Robots/FrankaPanda/       URDF, 메쉬, LICENSE, NOTICE
    │   ├── Settings/                 URP 설정 (템플릿 기본)
    │   ├── TutorialInfo/, Readme.asset   URP 템플릿 잔재 (안 씀)
    │   ├── New Material.mat          용도 [확인 필요]
    │   └── InputSystem_Actions.inputactions  템플릿 기본 (코드에서 안 씀)
    ├── Packages/manifest.json
    └── ProjectSettings/
```

- **`Assets/Plugins/RootMotion/`은 재배포 불가 에셋이라 열지도 읽지도 말 것** (CLAUDE.md). 지금 Assets 아래에 이 폴더는 없다.
- 참고 레포 `C:\Users\vr9th\Documents\Unity\ai-lab-unity`: 선생님(김재훈, krKooHoo) 원본의 포크(Apache-2.0). **읽기만** 하고, 쓰는 것은 `docs/personalDocs/curriculum.md`의 "진도 기록"·"용어장"뿐. 그쪽 CLAUDE.md는 이 프로젝트에 적용하지 않는다.

---

## 3. 아키텍처

### 주요 클래스와 책임

| 클래스 | 책임 | 읽는 것 / 쓰는 것 |
|---|---|---|
| `PandaStand` | 로봇 본체: q_ready 자세로 세우기, 관절 드라이브 설정, 중력 보상, **DLS IK(위치+방향 6개)** | 읽음: `panda-stand.json`, `Goal` Transform, `panda_hand_tcp` Transform / 씀: 관절 `xDrive.target`, `jointForce` |
| `PandaStandConfig` | `panda-stand.json` → C# 객체 | |
| `GoalKeyboard` | 키보드로 `Goal` 위치 이동, 스페이스바로 그리퍼 명령 | 씀: `Goal.position`, `Gripper.Grip()` |
| `Gripper` | 손가락 2개를 **힘(jointForce)** 으로 열고 닫기 | 읽음: `gripper.json` |
| `GripperConfig` | `gripper.json` → C# 객체 | |
| `Block` | 블록 콜라이더 `contactOffset` 설정 | 읽음: `block.json` |
| `BlockConfig` | `block.json` → C# 객체 | |
| `ReachTest` | IK 도달 오차 측정 실험 (지금 꺼 둠) | `Goal`을 정해진 만큼 옮기고 오차 로그 |
| `GripTest` | 사람 손 없이 자동으로 블록 쥐기 실험 (지금 켜져 있음) | `Goal` 이동, `Gripper.Grip()` |
| `SimpleInput` (static) | Input System 키보드·마우스 래퍼 | |

### 의존 관계와 데이터 흐름

```mermaid
flowchart LR
    KB[키보드] --> SI[SimpleInput]
    SI --> GK[GoalKeyboard]
    GK -- position --> G[(Goal Transform)]
    GK -- Grip bool --> GR[Gripper]
    GT[GripTest] -. 켜지면 GoalKeyboard를 끄고 대신 .-> G
    GT -. Grip true .-> GR
    RT[ReachTest] -. 지금 꺼짐 .-> G
    G -- 목표 위치·방향 --> PS[PandaStand]
    TCP[(panda_hand_tcp)] -- 실제 위치·방향 --> PS
    PS -- xDrive.target 도, jointForce --> AB[ArticulationBody 관절 7개]
    GR -- jointForce N --> F[손가락 2개]
    J1[panda-stand.json] --> PS
    J2[gripper.json] --> GR
    J3[block.json] --> BL[Block]
```

### PandaStand 한 물리 스텝(FixedUpdate) 안의 순서

```
1. 중력 보상: root.GetJointGravityForces → 관절마다 jointForce = 중력 토크
2. (첫 스텝은 건너뜀: poseApplied) 
3. (IK 첫 스텝에 한 번) goal.rotation = tcp.rotation   ← 목표 방향 = q_ready 손 방향
4. ReadJointAxes:          관절 위치, 핀(회전축) = -joints[i].transform.up
5. ComputeAnalyticJacobian: 위치 칸ᵢ = 핀ᵢ × (손끝 − 관절ᵢ)
6. poseError e(6개) = 위치 차이 3 + 회전 벡터 3   (ToRotationVector)
7. BuildDenominator:       d[k,j] = Σᵢ 칸ᵢ[k]·칸ᵢ[j] + 대각선 λ²   (6×6)
8. ComputeY:               d × y = e 를 가우스 소거로 풂
9. ComputeTheta:           Δθᵢ = 칸ᵢ · y
10. 목표 각도 = 실제 각도(jointPosition[0]) + Δθᵢ → SetTargetRad (rad → 도 변환은 여기서만)
```

### 사용한 패턴과 이유

| 패턴 | 어디 | 이유 |
|---|---|---|
| 설정 객체 + `static Load()` | `*Config.cs` 3개 | 기술 규칙 4: 실험 조건은 JSON으로 빼서 코드 수정 없이 바꾸고 기록한다 |
| 래퍼(Wrapper) | `SimpleInput` | 입력 API를 짧게. 학원 수업 코드 |
| 상태 기계(enum + switch) | `GripTest.Phase` | 실험 순서(접근→내리기→기다리기→쥐기→들기)를 단계별로 |
| **계산과 장치 분리** (style 규칙 7) | `PandaStand`의 `private static` 계산 함수들 | 계산은 숫자만 받고 돌려준다 → Unity 없이 검산 가능, 나중에 Isaac(Python)으로 옮기기 쉬움 |
| 배열을 Start에서 한 번만 할당 (style 규칙 8) | `denominator`, `poseError`, `dlsY` 등 | FixedUpdate 50 Hz에서 GC 쓰레기를 안 만들기 (VR 멀미 방지) |
| 싱글톤, 옵저버(이벤트) | 쓰지 않음 | 인스펙터 직접 참조로 연결 |

> 입력 장치를 갈아 끼우는 구조(키보드·VR → 같은 "목표 자세 + 그리퍼 명령" 출력)는 curriculum에 **[기획·미구현]**. 지금은 `GoalKeyboard`가 Goal을 직접 움직인다.

---

## 4. 핵심 스크립트 목록

경로 앞부분 `unity/panda-teleop-lab/Assets/` 생략.

| 파일 경로 | 클래스 | 역할 | 상태 |
|---|---|---|---|
| `Scripts/PandaStand.cs` | `PandaStand` | 서기·드라이브·중력 보상·6×6 DLS IK | **완료(동작)**, 다만 위치 오차 5.9 mm 미해결. `LogState` 호출과 `MeasureNumericJacobian` 코루틴 호출은 주석 처리. `SetTargetMeter`는 안 쓰임. 파일 맨 위 주석 "(1주차: 서기)"는 낡음 |
| `Scripts/PandaStandConfig.cs` | `PandaStandConfig` | `stiffnessNmprad`, `dampingNmsprad`, `qReadyRad[7]`, `lambda` | 완료 |
| `Scripts/GoalKeyboard.cs` | `GoalKeyboard` | W/S ±z, D/A ±x, E/Q ±y (Unity 월드), 0.1 m/s, Space = 쥐기 | 완료. 회전 입력은 없음 |
| `Scripts/Gripper.cs` | `Gripper` | 닫기 −35 N / 열기 +35 N, stiffness 0, damping 700, 손가락 contactOffset 0.001 | 동작. 닫힌 동안 **매 물리 스텝 Debug.Log** (측정용, 임시) |
| `Scripts/GripperConfig.cs` | `GripperConfig` | `gripForceN`, `dampingNspm`, `contactOffsetM` | 완료 |
| `Scripts/Block.cs` | `Block` | 블록 Collider `contactOffset` = 0.005 | 완료 |
| `Scripts/BlockConfig.cs` | `BlockConfig` | `blockContactOffsetM` | 완료 |
| `Scripts/ReachTest.cs` | `ReachTest` | Goal을 오프셋 5개(+z 5cm, +z 20cm, +y 5cm, −x 5cm, +z 100cm)로 옮기고, 손끝이 25스텝 연속 20 μm 미만 움직이면 오차(mm) 로그 | **임시로 꺼 둠**: `FixedUpdate` → `FixedUpdateOff`로 이름 바꿈, `Start`의 첫 오프셋 줄 주석. 되돌리려면 둘 다 복구 |
| `Scripts/GripTest.cs` | `GripTest` | 자동 쥐기 실험. 블록-TCP 거리(mm), 블록 각도, 손 기울기 로그 | 실험 코드. **씬에서 켜져 있음** |
| `Scripts/Util/SimpleInput.cs` | `Study.Utilities.SimpleInput` | 입력 래퍼 | 외부 코드(학원 수업, 라이선스 표기 없음, 출처 주석 있음) |
| `TutorialInfo/Scripts/*` | `Readme`, `ReadmeEditor` | URP 템플릿 | 안 씀 |

### 설정 JSON (`Assets/StreamingAssets/`)

```json
// panda-stand.json
{ "stiffnessNmprad": 600, "dampingNmsprad": 50,
  "qReadyRad": [0, -0.7853982, 0, -2.3561945, 0, 1.5707964, 0.7853982],
  "lambda": 0.1 }
// gripper.json
{ "gripForceN": 35, "dampingNspm": 700, "contactOffsetM": 0.001 }
// block.json
{ "blockContactOffsetM": 0.005 }
```
- `qReadyRad`: Panda의 표준 준비 자세(라디안). URDF 관절 순서 j1~j7
- 시드(seed)는 아직 어느 JSON에도 없다 (기술 규칙 4 미적용 부분)

---

## 5. 씬 / 프리팹 / ScriptableObject

### 씬
| 씬 | 역할 | Build Settings |
|---|---|---|
| `Assets/Scenes/SampleScene.unity` | 유일한 작업 씬. 로봇 + 블록 + 목표점 + 실험 오브젝트 | 0번, 켜짐 |

### SampleScene 주요 오브젝트
| 오브젝트 | 붙은 컴포넌트 | 메모 |
|---|---|---|
| `panda` (원점) → `panda_link0` ~ `panda_link8`, `panda_hand`, `panda_hand_tcp`, `panda_leftfinger`, `panda_rightfinger` | URDF 임포터가 만든 `ArticulationBody` 계층 | 로봇은 Unity **+z**를 본다 |
| `Goal` | `GoalKeyboard` | IK 목표. 위치 (0, 0.487, 0.307) |
| `Cube` | `Block`, `Rigidbody`(0.1 kg), BoxCollider | 블록 5 cm 정육면체, 위치 (0, 0.034, 0.49) |
| `PandaStand` | `PandaStand` | |
| `Gripper` | `Gripper` | |
| `ReachTest` | `ReachTest` | **오브젝트 자체가 꺼져 있음**(Hierarchy 체크 해제, 씬 파일 `m_IsActive: 0`). 코드도 `FixedUpdateOff`로 막혀 있어 두 곳 다 되살려야 동작 |
| `GripTeset` (이름 오타) | `GripTest` | **켜져 있음** → Play 시 자동 실험 |
| `Plane`, `Main Camera`, `Directional Light`, `Global Volume` | | |

### 인스펙터에서 꼭 연결해야 하는 참조 (현재 씬에 연결된 상태 그대로)
| 컴포넌트 | 필드 | 연결 대상 |
|---|---|---|
| `PandaStand` | `root` | `panda_link0` |
| | `joints` (7칸) | `panda_link1` ~ `panda_link7` **순서대로** |
| | `tcpTransform` | `panda_hand_tcp` |
| | `goal` | `Goal` |
| | `useGravityCompensation` | ✔ |
| `Gripper` | `finger1` / `finger2` | `panda_leftfinger` / `panda_rightfinger` |
| `GoalKeyboard` | `gripper`, `goalTransform` | `Gripper`, `Goal` |
| `ReachTest` | `tcpTransform`, `goalTransform` | `panda_hand_tcp`, `Goal` |
| `GripTest` | `goalTransform`, `tcpTransform`, `gripper`, `goalKeyboard`, `block` | `Goal`, `panda_hand_tcp`, `Gripper`, `Goal`의 GoalKeyboard, `Cube`의 Rigidbody |

### 프리팹 / ScriptableObject
- 내가 만든 프리팹·ScriptableObject는 **없다**. `Robots/FrankaPanda/.../collision/*.prefab`은 URDF 임포터가 만든 메쉬 프리팹
- 설정은 ScriptableObject가 아니라 JSON으로 한다 (기술 규칙 4)

---

## 6. 진행 현황

### ✅ 완료 (커밋 기준)
| 일자 | 내용 | 잰 숫자 |
|---|---|---|
| 11/27 | URDF 임포트 (`0d5c7a5`) | |
| 11/30~12/3 | stiffness·damping, 중력 보상, 처짐 계산, 설정 JSON 읽기 | 보상 끔: 손끝 처짐 **19.8 mm** (예측 20.6 mm의 0.96배), 관절 오차 j2 −0.0073, j4 0.0370 rad. 보상 켬: 관절 오차 7개 모두 0.0000 rad, 처짐 0.1 mm 미만. 손으로 계산한 중력 토크 τ₂·τ₄·τ₆이 Unity `GetJointGravityForces`와 크기 0.1% 안에서 일치 (curriculum 수업 10·11·13) |
| 12/7 | 해석 vs 수치 자코비안 비교 (`ede5b8d`) | 일곱 관절 모두 차이 0.3~0.5% |
| 12/9 | DLS IK 위치 3개 (`284c379`), 키보드 조종 (`88348d4`) | |
| 12/9 | IK 도달 오차 표, λ를 JSON으로 0.01→0.1 (`282baad`) | 아래 표 |
| 12/9 | 코드 스타일 규칙·실패 기록 문서, 6주 일정 폐기·단계 7~9 로드맵 | |
| 12/10 | 그리퍼 힘 제어, 스페이스바, gripper.json (`d4c938a`) | 0 → 0.04 m 닫힘 0.80초, 빈손이면 0.0010에서 멈춤 |
| 12/10 | 블록 contactOffset, 자동 쥐기 실험 GripTest (`44b6a52`) | 처음 막히는 곳 = 블록 폭/2 + offset 합 (5번 모두 예측과 같음), 사람 손 없이 9.5초 동안 안 빠짐, 손 18° 기울어짐 |
| 12/10 | 공부 책 `docs/study-book.html` | |
| 12/14 | **IK에 방향 추가: 6×6 분모 + 가우스 소거** (`70b61ef`) | 손 방향 오차 18°(0.314 rad) → 0.000~0.001 rad, 위치 오차 약 5.9 mm |

IK 도달 오차 표 (위치만 맞추던 IK, `282baad`, Unity 월드, 로봇은 +z를 봄):

| goal 옮김 | λ=0.01 | λ=0.1 |
|---|---|---|
| +z 5 cm | 6.4 μm | 6.8 μm |
| +z 20 cm | 10.1 μm | 9.3 μm |
| +y 5 cm | 6.1 μm | 6.5 μm |
| −x 5 cm | 5.9 μm | 5.8 μm |
| +z 100 cm (도달 불가) | 안 멈춤 | 368.5 mm, 멈춤 |

### 🔧 진행 중
- **2단계 IK 마무리**: 방향 추가 후 위치 오차 5.9 mm (위치만 할 때는 μm 수준이었다). 원인 미확인. 방향 포함 도달 오차 표를 다시 재야 함
- **3단계 블록 집기**: 그리퍼 힘 제어·자동 쥐기는 됨. 키보드로 들어 옮기기 → 놓기 → 성공 판정은 안 됨. `GripTest.liftAfterHold`(들기)는 있으나 켜서 잰 기록 **[확인 필요]**
- **수업(이론)**: 수업 22까지. 6×6 분모 증명, Δθ = 칸·y가 내적인 이유는 "레시피로 받음, 증명 미룸"

### ⬜ 아직 시작 안 함
- 2단계: **VR 컨트롤러 조종** (헤드셋을 지금 못 써서 미룸). 키보드 회전 입력
- 3단계: 에피소드 기록 `.jsonl`, 재생, 10대 그대로 재생(기준선), 성공 판정, 시드
- 4~6단계: 시연 증강(구간 나누기, 블록 기준 경로 변환), 생성 500개, 데이터 검사·공개
- 7~9단계: 카메라 합성 데이터, 정책 학습, Isaac Lab 이전
- 문서: Panda 모델 출처 URL·저작자·라이선스를 `docs/`에 적기(기술 규칙 3), 내 코드 라이선스 정하기
- 숙제: 수업 5 요약 한 장(수업마다 식 한 줄 + 숫자 예 하나), 5-8 Unity ↔ ROS 좌표(VR 붙일 때), 오일러 각 비교

---

## 7. 알려진 버그와 제약 사항

| # | 증상 | 재현 | 추정 원인 | 시도한 것 |
|---|---|---|---|---|
| 1 | **방향 포함 IK에서 손끝 위치 오차 약 5.9 mm가 남음** | 재는 방법이 기록에 없음 **[확인 필요]**: 로봇이 멈춘 뒤 잰 것인지, Goal이 움직이는 중(키보드 또는 `GripTest`)에 잰 것인지 모른다. 이걸 먼저 가려야 한다 (9장 1번) | **모름.** 12/14 수업 끝에 든 후보: λ, 드라이브 추종, 중력. 아래 "5.9 mm 후보 정리" 참고 | 아직 없음 |
| 2 | Play하면 키보드가 안 먹음 | 씬 그대로 Play | `GripTest.Start()`가 `goalKeyboard.enabled = false` | 의도된 동작. 조종하려면 `GripTeset` 끄기 |
| 3 | 손가락이 기본 설정에서 간격 2 cm에서 막힘, 비대칭으로 움직임 | contactOffset 기본 0.01일 때 | 손가락끼리 contactOffset(0.01×2 = 2 cm)에서 접촉 시작. 손가락2 콜라이더만 끄니 둘 다 0까지 닫힘 | 손가락 contactOffset 0.001로 해결. 비대칭 이유는 미해명 |
| 4 | 그리퍼가 블록을 계속 누르면 offset을 넘어 블록 면까지 파고듦 | GripTest | 힘 제어 + 접촉 처리 | 관찰만 함 |
| 5 | 첫 FixedUpdate에서 IK가 미친 듯이 움직임 | (해결됨) | 첫 스텝의 Transform은 Start에서 놓은 q_ready가 반영되기 전 (손끝 y ≈ 0.823, Δp ≈ −34 cm) | `poseApplied` 플래그로 첫 스텝 건너뜀 |
| 6 | IK가 목표 근처에서 흔들림 | (해결됨) | 목표 각도에 Δθ를 계속 쌓음 + 모터 지연 | 목표 = **실제 각도** + Δθ |
| 7 | 도달 불가 목표(+z 100 cm)에서 λ=0.01이면 안 멈춤 | ReachTest 5번째 오프셋 | 특이 자세 근처에서 Δθ 폭주 | λ = 0.1로 멈춤 (368.5 mm 오차) |
| 8 | 한 스텝 처짐 약 3 μm | 수치 자코비안 측정 | 원인 미확인 [확인 필요] | 곁가지로 미룸 |
| 9 | `Gripper`가 닫힌 동안 매 스텝 로그 → 콘솔이 넘침 | Space 누르고 있기 | 측정용 임시 로그 | 필요 없으면 지우기 |

### 5.9 mm 후보 정리 **[제안·미검증]** (Claude가 12/15 검토 때 코드를 보고 세운 가설. 하나도 재지 않았다)

먼저 알아 둘 것: 지금 코드에서 로봇이 **완전히 멈춰 있고** 중력 보상이 정확하면, 위치 오차는 0이어야 한다.
- 이유: 멈춰 있으면 드라이브 힘 = stiffness × (목표 − 실제) = stiffness × Δθ = 0 → Δθ = 0. Δθᵢ = 칸ᵢ · y이고 7관절 칸이 6방향을 다 덮으면(특이 자세가 아니면) Δθ = 0은 y = 0, 즉 e = 0일 때뿐이다
- 그래서 처음 초안의 가설 "위치와 방향을 같은 무게로 섞어서 균형 잡힌 자리"는 **멈춘 상태의 오차로는 성립하지 않는다** (무게는 가는 길만 바꾸고 도착점은 못 바꾼다). 이 가설은 지웠다
- 남는 오차가 있다면 **바깥에서 미는 힘**이 있거나 **아직 움직이는 중**이라는 뜻이다

| 후보 | 왜 의심하나 | 예측 숫자 | 확인 방법 |
|---|---|---|---|
| A. 움직이는 중에 잼 (드라이브 지연) | 움직이는 동안은 damping × 속도를 stiffness × Δθ가 버텨야 해서 Δθ ≠ 0. 손끝 지연 ≈ (damping ÷ stiffness) × 손끝 속도. 선생님 레포 Scene 02가 같은 현상을 쟀다("목표 위치만 주면 관절마다 (d/k)·q̇만큼 늦는다") | d/k = 50/600 = 0.083 s → `GripTest` 0.05 m/s면 **4.2 mm**, 키보드 0.1 m/s면 **8.3 mm**. 5.9 mm가 이 사이에 있다 | `ReachTest`(25스텝 정지 뒤에 잼)로 다시 재기. 멈춘 뒤 μm로 떨어지면 A가 맞다 |
| B. 손·손가락이 블록이나 바닥에 닿음 | `GripTest`는 `graspHeightM = 0` → TCP를 블록 가운데까지 내린다. 손이 무언가를 누르면 그 반작용이 바깥 힘이 된다 | 모름 | `GripTeset` 끄고 공중에서 재기 |
| C. 블록 무게를 보상이 모름 | 쥔 블록(0.1 kg)은 `GetJointGravityForces`에 안 들어간다 | 0.1 kg × 9.81 × 약 0.5 m ≈ 0.5 N·m → ÷ 600 ≈ 0.8 mrad → × 0.5 m = 손끝 **약 0.4 mm**. 5.9 mm를 혼자 설명하기엔 작다 | 블록 없이 재기 |
| D. λ | λ는 브레이크라 도착 속도를 바꾼다. 멈춘 상태의 도착점은 위 이유로 못 바꾼다 | 멈춘 상태면 영향 없음 | λ 0.1 / 0.05로 `ReachTest` |

제약:
- `jointForce`를 다음 스텝에 다시 넣지 않으면 남는지 0이 되는지는 **안 재 봤다** (failures.md 12/10). 지금 코드는 매 스텝 다시 넣으니 문제는 없음
- 회전(관절 각도) 드라이브 `target`은 **도** 단위, 손가락(직선 관절)은 **m**. 변환은 `SetTargetRad` 한 곳에서만
- 키보드 조종은 위치만, 손 방향은 q_ready 손 방향으로 고정

---

## 8. 주요 결정 기록

### 내가 결정한 것

| 결정 | 이유 | 버린 대안 |
|---|---|---|
| 로봇은 `ArticulationBody` | 긴 체인에서 오차가 안 쌓임 | Rigidbody + Joint (무너짐) |
| ai-lab-unity와 분리된 새 레포 (11/27) | 선생님 레포 안에서 만들면 내 작업으로 안 보임 | ai-lab-unity 안에 만들기 |
| 이야기를 **시연 증강**으로 (12/4) | 목표 직무의 핵심 과제. "10대 복제 재생"은 잴 게 없어 약함 | 스마트 팩토리(같은 조건 10대 재생). 작업 셀 10대는 생성기·평가 환경으로 남김 |
| 일정·마감 폐기, 범위를 넓힘 (12/9) | 6주 계획의 야망이 작았음 | 6주(11/27~1/7), 학원 발표(12/15 → 없어짐) |
| 1부 Unity, 뒤에 Isaac Sim/Lab(Python)으로 이전 | 공고에 Python·Isaac·MuJoCo가 많음. PC GPU가 부족해 클라우드 GPU 예정 | |
| **방식 B**: 코드는 내가 짜고 AI는 가르치고 확인 | 면접에서 설명할 수 있어야 함 | AI가 코드 작성 |
| DLS IK 직접 구현 | 이해와 숫자 비교가 목적 | MoveIt IK (곁가지 단계에서 비교용으로) |
| 목표 각도 = 실제 각도 + Δθ | 목표에 쌓으면 모터 지연으로 흔들림 | 목표 각도에 누적 |
| λ = 0.1 | 도달 불가 목표에서 멈춤, 도달 오차 차이 거의 없음 | 0.01 |
| 6×6 분모를 `float[,]` + **가우스 소거** | `Matrix4x4`는 4×4까지 | `Matrix4x4.inverse` |
| 쿼터니언 → 회전 벡터를 직접 구현 (`ToRotationVector`) | `Quaternion.ToAngleAxis`는 도 단위(규칙 3 위반)이고 짧은 길 처리가 따로 필요 | `ToAngleAxis` (나중에 검산용으로만) |
| 목표 방향 = IK 첫 스텝의 손 방향 복사 | Goal 회전 (0,0,0)을 따라가 팔이 뒤틀림 | Goal 회전 그대로 |
| 그리퍼는 **힘 제어**(stiffness 0, ±35 N, damping 700) | 물체를 쥐는 힘을 직접 정함 | 위치 목표 드라이브 [이유 상세 확인 필요] |
| 손가락 contactOffset 0.001, 블록 0.005 | 기본 0.01이면 손가락끼리 2 cm에서 막힘(측정). 0.001 = 한 스텝 이동량, 뚫리지 않음 | 기본값 |
| 코드 스타일 9개 규칙 (`docs/style.md`) | 규칙마다 "왜"가 있음 | |
| Claude 실패는 `failures.md`에 묻지 말고 바로 적기 (12/10) | 왕복이 수업 흐름을 끊음 | 적을지 먼저 묻기 |
| VR 조종은 뒤로 미룸 | 지금 헤드셋을 쓸 수 없음 | |

### Claude가 제안만 했고 아직 적용·결정 안 된 것
- **[제안·미적용]** style 규칙 10 후보 "인자 이름 ≠ 필드 이름" — "왜"를 못 정해서 보류
- **[제안·미적용]** failures.md의 "검증 안 한 가정·숫자로 단정" 4건을 규칙으로 올릴지 — 같이 정하기로 함
- **[제안·미적용]** 공부 책에 용어 대응표 넣기 (손끝 = end-effector/TCP, 칸 = 자코비안 열, 핀 = 관절 축)
- **[제안·미적용]** Unity와 Isaac Sim에서 같은 Panda·같은 게인으로 추종 오차를 비교하는 표
- **[기획·미구현]** 실험 설정 JSON 초안 (`docs/smart-factory-plan.md` 7장): `seed`, `cellCount`, `block.positionRangeM`, `success.toleranceM` 등
- **[기획·미구현]** 성공 판정: 로봇이 손을 펴고 물러난 뒤, 블록 속도 1 cm/s 미만, 블록 중심이 목표 칸 중심에서 2 cm 안
- **[기획·미구현]** 흔들 변수 순서: 블록 위치 ±2 cm → 블록 z 회전 ±15° → 무게·마찰
- **[기획·미구현]** 1단계 그대로 재생 예측: 성공률 약 25% (±1 cm 여유 / ±2 cm 범위, 두 축)
- **[기획·미구현]** 입력 장치 교체 구조, VR 클러치·이동 배율·떨림 필터 (curriculum 1단계)

### 문서끼리 안 맞는 곳
- `CLAUDE.md`의 "아직 안 배운 것: 정기구학, 자코비안, IK"는 낡았다. 진도 기록과 공부 책에는 셋 다 배움/레시피로 되어 있음
- `docs/smart-factory-plan.md`, `production-plan.md`의 주차·날짜는 폐기된 것
- ai-lab-unity `curriculum.md` 진도 기록에 **12/9~10 수업(키보드, IK 도달 오차 표, 그리퍼)이 빠져 있다.** 그 기간 내용은 이 문서 6장과 커밋 `88348d4`, `282baad`, `06e050e`, `d4c938a`, `44b6a52` 메시지가 대신한다
- curriculum의 1단계 체크리스트(A1~A3, VR 등)는 체크가 안 된 채 남아 있다. 실제 진행은 이 문서 6장이 맞다

---

## 9. 다음 할 일 (우선순위순)

### 1. IK 위치 오차 5.9 mm 원인 재기 — 난이도 중
- 시작 파일: `Scripts/ReachTest.cs`, `StreamingAssets/panda-stand.json`
- 할 일:
  1. 씬에서 `GripTeset` 오브젝트 끄기 (켜져 있으면 `GoalKeyboard`가 꺼지고 Goal을 블록 쪽으로 끌고 간다)
  2. 씬에서 **`ReachTest` 오브젝트 켜기** (지금 Hierarchy에서 꺼져 있다)
  3. `ReachTest.cs`의 `FixedUpdateOff` → `FixedUpdate`로 이름 되돌리고, `Start`의 `goalTransform.position = startGoal + offsets[0];` 주석 풀기
  4. **Play 전에 예측부터 적기**: 7장 "5.9 mm 후보 정리"의 A가 맞다면, 멈춘 뒤 재는 `ReachTest`에서는 μm 수준이 나와야 한다
  5. Play → Console의 `오차: ...mm` 다섯 줄을 위치만 하던 표(6장)와 나란히 적기
  6. 멈춘 뒤에도 mm 단위가 남으면: 한 번에 한 변수만 바꿔 표로 — λ (0.1 / 0.05), `useGravityCompensation` 켬/끔, stiffness (600 / 1200). 로그에 방향 오차(rad, `PandaStand`의 `rotationVector.magnitude`)도 같이 찍기
  7. 멈춘 뒤 μm로 떨어지면: 5.9 mm는 "움직이는 중의 지연"이었다는 뜻 → Goal을 0.05·0.1 m/s로 움직이며 지연을 재서 (damping ÷ stiffness) × 속도 예측(4.2 mm, 8.3 mm)과 비교
- 결과로 "방향 포함 IK 도달 오차 표"를 커밋 메시지나 docs에 남김
- 다 쟀으면 `ReachTest`를 다시 끌지, 계속 둘지 정하기 (`GripTest`와 동시에 켜면 둘 다 Goal을 움직여 충돌한다)

### 2. 키보드로 블록 들어 옮기기 + 성공 판정 — 난이도 중
- 시작 파일: `Scripts/GripTest.cs` (`liftAfterHold = true`로 먼저 자동 들기 측정), 새 스크립트 `SuccessJudge.cs`(가칭)
- 성공 기준은 `smart-factory-plan.md` 5장 값 사용, 기준값은 JSON으로

### 3. 에피소드 기록 `.jsonl` — 난이도 중
- 새 스크립트 `EpisodeRecorder.cs`(가칭), 출력은 저장소 루트 `data/` (커밋 안 함)
- 한 줄 = 한 물리 스텝. 최소: 시간, 관절 목표값(rad)과 실제값(rad) 7개씩, 손가락, Goal 위치·방향, 그리퍼 명령, 블록 위치·방향
- 각도는 **라디안**, 좌표 기준(Unity 월드인지 로봇 기준인지)을 첫 줄 메타데이터에
- FixedUpdate에서 `new 배열` 금지 (style 규칙 8) → `StringBuilder` 재사용

### 4. 재생 + 재생 일치도 — 난이도 중
- 기록한 관절 목표값을 그대로 넣어 다시 돌리고 관절 오차(rad)를 잼

### 5. 시드와 실험 설정 JSON — 난이도 하
- `smart-factory-plan.md` 7장 초안으로 `experiment.json`(가칭). `System.Random(seed)`로 블록 위치 생성

### 6. Panda 10대 그대로 재생(기준선) + 성공률 — 난이도 상
- 로봇을 여러 대 복제했을 때 `PandaStand`의 인스펙터 참조를 코드로 찾게 바꿔야 함. 대수에 따른 물리 스텝 시간도 잼

### 7. VR 조종 (헤드셋을 쓸 수 있을 때) — 난이도 상
- OpenXR, XR Interaction Toolkit 설치 → 컨트롤러 위치를 Goal로. 클러치(그립 버튼), 이동 배율, Unity↔ROS 좌표 변환은 한 곳에

### 8. 정리 작업 — 난이도 하
- Panda 모델 출처 URL·저작자·라이선스를 `docs/`에 적기 (기술 규칙 3)
- `CLAUDE.md` "아직 안 배운 것" 갱신, `PandaStand.cs` 맨 위 주석 갱신, 오브젝트 이름 `GripTeset` → `GripTest`
- `Gripper`의 매 스텝 로그 정리
- 수업 5 요약 한 장, 오일러 각 비교 숙제

그다음은 `README.md`의 단계 4~9 표 순서대로.

---

## 10. 실행 및 빌드 방법

### 처음 열 때
1. **git 설치 확인** (URDF Importer 패키지를 GitHub URL에서 받음)
2. Unity Hub → Add → `C:\Users\vr9th\Documents\Unity\panda-teleop-lab\unity\panda-teleop-lab` 선택 → Unity **6000.3.15f1**로 열기
3. 첫 실행 때 `Library/` 생성으로 몇 분 걸림
4. `Assets/Scenes/SampleScene.unity` 열기

### 테스트
| 하고 싶은 것 | 방법 |
|---|---|
| 키보드 조종 | Hierarchy에서 `GripTeset` 끄기 → Play. W/S = ±z, D/A = ±x, E/Q = ±y, Space 누르는 동안 쥐기 (Game 창 클릭해 포커스) |
| 자동 쥐기 실험 | `GripTeset` 켜고 Play. Console에 `[GripTest]` 로그 |
| IK 도달 오차 | 9장 1번 순서대로 `ReachTest` 되살리기 (오브젝트 켜기 + `FixedUpdateOff` 이름 되돌리기 + `Start` 주석 풀기, 세 가지 다) |
| 처짐·중력 로그 | `PandaStand.FixedUpdate`의 `//LogState(gravityForces);` 주석 풀기 |
| 해석 vs 수치 자코비안 | `PandaStand.Start`의 `//StartCoroutine(MeasureNumericJacobian());` 주석 풀기 |
| 값 바꾸기 | `Assets/StreamingAssets/*.json` 수정 후 다시 Play (코드 수정 불필요) |

### 빌드
- 지금까지 빌드는 하지 않고 에디터 Play로만 실험함 **[확인 필요]**
- Build Settings: `SampleScene` 하나. 대상 플랫폼 설정 **[확인 필요]**
- StreamingAssets의 JSON은 빌드에 그대로 들어간다

### 저장소 규칙
- `main`에 직접 커밋, 커밋 메시지 **한국어**. 커밋 메시지 본문에 잰 숫자를 적어 온 관례가 있음
- `data/`는 커밋 안 함. `Library/`, `Temp/` 등은 `.gitignore`

---

## 11. 학습 노트

자세한 식·숫자 예·그림은 **`docs/study-book.html`** (12장)과 ai-lab-unity `docs/personalDocs/curriculum.md` "진도 기록"·"용어장"에 있다.

### 핵심 개념 요약
| 개념 | 한두 줄 설명 | 식 |
|---|---|---|
| 좌표계 | URDF는 오른손, X 앞·Y 왼쪽·Z 위, 라디안. Unity는 왼손, Z 앞·X 오른쪽·Y 위, 도. 이 프로젝트에서 로봇은 Unity +z를 봄 | |
| 관절 드라이브 | 용수철(stiffness) + 브레이크(damping)로 목표 각도를 따라감 | 토크 = stiffness × (목표 − 실제) − damping × 속도 |
| 중력 보상 | 중력이 관절을 누르는 토크를 미리 계산해 더해 줌 → 처짐이 줄어듦 | `GetJointGravityForces` → `jointForce` |
| 처짐 | 0.01 rad 처짐 × 팔 0.5 m = 손끝 5 mm | |
| 자코비안 칸(열) | 관절 i가 1 rad 돌 때 손끝이 움직이는 방향과 거리 | 위치 칸ᵢ = 핀ᵢ × (손끝 − 관절ᵢ), 방향 칸ᵢ = 핀ᵢ |
| 핀 | 관절 회전축 방향. 임포트한 Panda에서는 `-transform.up` | |
| DLS IK | 손끝 오차를 알 때 관절 회전량을 구함. λ는 특이 자세에서 폭주를 막는 브레이크 | 1관절: Δθ = J·e ÷ (J² + λ²). 다관절: (Σ 칸·칸ᵀ + λ²I) y = e, Δθᵢ = 칸ᵢ · y |
| λ의 뜻 | λ = 0.1 → 관절 1 rad 돌리기 = 손끝 10 cm 못 맞히기와 같은 벌점 | |
| 회전 벡터 | 방향 = 회전축, 길이 = 각도(rad) | |
| 쿼터니언 → 회전 벡터 | w < 0이면 네 칸 부호 뒤집기(짧은 길), θ = 2·acos(w), 축 = (x,y,z) ÷ sin(θ/2) | 차이 r = q_목표 · q_현재⁻¹ |
| 가우스 소거 | 연립방정식 d·y = e를 위에서 아래로 0 만들고(소거), 아래부터 거꾸로 대입 | factor = d[i,k] / d[k,k] |
| contactOffset | 콜라이더가 실제로 닿기 전 이 거리부터 접촉 계산 시작. 양쪽 합만큼 떨어져서 멈춤 | |

### 막혔을 때 먼저 읽을 참고 레포 파일 (ai-lab-unity, 읽기만)
경로 앞부분 `C:\Users\vr9th\Documents\Unity\ai-lab-unity\` 생략. 읽고 이해한 뒤 내 손으로 다시 쓴다(방식 B). 복사하면 그 자리에 출처·Apache-2.0 표기.

| 막힌 주제 | 파일 |
|---|---|
| DLS IK 구현 | `unity/RobotLab/Assets/Scripts/Control/InverseKinematics/Robot/DlsSolver.cs`, `DlsOptionsModel.cs` |
| IK 이론 근거 | `docs/ik/arm-solver-notes.md` |
| 움직일 때 추종 지연, 궤적 | `docs/experiments/2026-11-13-joint-trajectory.md`, `unity/RobotLab/Assets/Scripts/Control/Trajectories/` |
| 중력 보상·서 있기 | `docs/experiments/2026-11-08-robot-stand.md`, `unity/RobotLab/Assets/Scripts/Articulation/Standing/ArticulationStandRig.cs` |
| 에피소드 기록 형식 (3단계) | `docs/scenes/teleop-spec.md`, `unity/RobotLab/Assets/Scripts/Recording/EpisodeRowDto.cs` (`EpisodeFile` 클래스도 이 파일 안에 있음) |
| 파지 물리 (3단계 이후) | `docs/experiments/2026-11-14-pick-grasp.md` |
| 내 수업 진도·용어장 | `docs/personalDocs/curriculum.md` |

`Assets/Plugins/RootMotion/`은 재배포 불가 에셋이라 열지도 읽지도 않는다.

### 막혔을 때 검색 키워드
- `Unity ArticulationBody xDrive target degrees`, `ArticulationBody GetJointGravityForces`, `ArticulationReducedSpace jointPosition`
- `URDF Importer Unity ArticulationBody`, `Franka Panda q_ready joint values`
- `damped least squares inverse kinematics`, `Jacobian transpose geometric jacobian revolute joint`
- `quaternion to rotation vector axis angle`, `orientation error quaternion inverse kinematics`
- `Gaussian elimination back substitution`, `partial pivoting`
- `PhysX contact offset`, `Unity Collider.contactOffset`
- `MimicGen demonstration augmentation`, `robosuite`, `LeRobot dataset format`
- `Unity OpenXR Meta Quest 3 Link XR Interaction Toolkit`
- 교재: *Modern Robotics* 4~6장 (정기구학, 자코비안, 수치 IK)

---

## 12. 다음 AI용 컨텍스트 복원 프롬프트

```text
너는 내 Unity 로봇 시뮬레이션 프로젝트의 선생님이자 리뷰어다.

[프로젝트]
panda-teleop-lab: VR·키보드 원격 조종으로 Franka Panda 로봇팔 시연 데이터를 모으고, 시연 몇 개를 블록 위치·방향이 다른 성공 시연 수백 개로 늘리는(시연 증강, MimicGen 식) Unity 시뮬레이터. 결과물은 "재 보니 이렇더라" 숫자 표. 로봇 시뮬레이션·합성 데이터 엔지니어 취업용 포트폴리오(GitHub Gryphon34/panda-teleop-lab, 공개). 일정·마감 없음, 범위를 줄이자는 제안 금지.
Unity 6000.3.15f1, URP, 새 Input System, URDF Importer v0.5.2. 물리 50 Hz. 씬은 Assets/Scenes/SampleScene.unity 하나.

[나]
게임(Unity) 개발 출신. C#·Unity 기초 문법은 설명하지 마. 로봇·물리 개념은 처음.

[작업 방식 - 가장 중요]
- 코드는 내가 직접 짠다. 너는 설명하고, 내가 할 단계를 하나씩 낸다. 내 답이 맞는지 틀렸는지 먼저 말한다. 답을 바로 주지 말고, 막히면 더 잘게 나눠 빈칸을 채우게 한다.
- 한 메시지에 질문 하나, 주제 하나. 곁가지는 본론 끝난 뒤.
- 새 단계·식 앞에 "왜 하나 / 앞의 어느 식·코드에서 왔나"를 한 줄 먼저.
- 그림·비유보다 숫자 예와 한 줄씩 따지는 설명. 작은 산수도 네가 해서 표로 보여 준다.
- 좌표·각도를 말할 때 기준(Unity 월드 / URDF)을 먼저 밝힌다. 방향은 축 이름(+x, −z)으로만.
- 내가 틀린 곳은 대부분 번호 세기(0부터/1부터, 끝 포함 여부)다. 표 + n=3 같은 작은 예를 넣으면 이해한다.
- 너 스스로 확인하지 않은 가정·숫자로 단정하지 마(전에 이걸로 4번 틀렸다). 파일을 읽고 말해라.
- 네가 틀린 게 드러나면 docs/failures.md에 바로 적는다.

[기술 규칙]
1. 로봇은 ArticulationBody (Rigidbody+Joint 금지)
2. 좌표·단위 변환은 한 곳에. 기록 데이터 각도는 라디안. 드라이브 target은 도 → SetTargetRad 안에서만 변환
3. 로봇 모델 LICENSE/NOTICE 유지, 출처는 docs/에
4. 실험 조건은 JSON(Assets/StreamingAssets/), 시드 포함
5. 기록은 .jsonl, 한 줄 한 스텝, 목표값과 실제값 둘 다
코드 스타일은 docs/style.md 9개 규칙(필드 맨 위, 변수 이름에 단위 qReadyRad·gripForceN, 식 주석, 계산과 장치 분리 = static 순수 함수, FixedUpdate 안 new 배열 금지 등).
Assets/Plugins/RootMotion/은 재배포 불가라 열지 마.

[코드 현황 - Assets/Scripts/]
PandaStand.cs: q_ready 세우기, 드라이브(stiffness 600, damping 50), 중력 보상, 6×6 DLS IK
  (ReadJointAxes → ComputeAnalyticJacobian 칸=핀×(손끝−관절) → poseError=위치3+회전벡터3(ToRotationVector)
   → BuildDenominator d=Σ칸칸ᵀ+λ²I → ComputeY 가우스 소거 → ComputeTheta Δθ=칸·y → 목표=실제각도+Δθ). λ=0.1
GoalKeyboard.cs: WASDQE로 Goal 이동 0.1 m/s, Space=쥐기
Gripper.cs: 손가락 jointForce ±35 N, damping 700, contactOffset 0.001
Block.cs: 블록 contactOffset 0.005
ReachTest.cs: IK 도달 오차 실험(지금 씬 오브젝트도 꺼져 있고 코드도 FixedUpdateOff로 막아 둠)
GripTest.cs: 자동 쥐기 실험(씬의 GripTeset 오브젝트, 지금 켜져 있어 GoalKeyboard를 끔)

[진행]
1단계(URDF, 중력 보상, 처짐, JSON) 끝. 2단계: DLS IK(위치+방향)·키보드 끝, VR 미착수(헤드셋 없음).
3단계: 그리퍼·자동 쥐기만. 기록·재생·성공 판정·시드 미착수.
측정: 위치만 IK 도달 오차 6~10 μm(멈춘 뒤 잼). 방향 추가 후 방향 오차 18°→0.001 rad, 그러나 위치 오차 약 5.9 mm(원인 미확인, 멈춘 뒤 잰 건지 움직이는 중에 잰 건지 기록 없음).
가설(미검증): 멈춘 상태에서 중력 보상이 정확하면 오차는 0이어야 하므로(Δθ=0 ⇔ e=0), 5.9 mm는 움직이는 중의 드라이브 지연((damping/stiffness)×손끝 속도 = 0.083 s × 0.05~0.1 m/s = 4.2~8.3 mm)이거나 손이 블록·바닥에 닿은 바깥 힘일 수 있다.
배운 것: 회전행렬, 쿼터니언, 드라이브, 중력 보상, 정기구학, 자코비안, DLS(1관절 증명, 6×6은 레시피), 회전 벡터, 가우스 소거.
안 배운 것: 6×6 분모 증명, 각속도는 개념만.

[다음 할 일]
1) 5.9 mm 위치 오차 원인 재기: 먼저 ReachTest(멈춘 뒤 잼)로 다시 재서 지연인지 가르고, 남으면 λ·중력 보상·stiffness를 하나씩 바꿔 표
2) 블록 들어 옮기기 + 성공 판정  3) 에피소드 .jsonl 기록  4) 재생 일치도  5) 시드 설정 JSON
6) Panda 10대 그대로 재생 기준선  7) VR  → 이후 README 단계 4~9(시연 증강, 카메라 합성 데이터, 정책 학습, Isaac Lab)

자세한 내용은 저장소의 docs/handover.md, README.md, CLAUDE.md, docs/style.md, docs/study-book.html을 먼저 읽어라.
첫 응답에서는 지금 할 일 1번의 첫 단계 하나만 내라.
```

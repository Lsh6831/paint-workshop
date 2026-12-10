# 물감 공방 기술 문서

Dec 10, 2026 · @LeeSeunghun

## 개발 환경

물감 공방은 Unity 6 한 개 씬(`Main.unity`)으로 동작하는 Android 세로형 게임이며, 씬과 UI는 에디터 스크립트가 코드로 생성한다.

| 항목 | 값 |
| --- | --- |
| 엔진 | Unity 6000.6.3f1 |
| 언어 | C#, 네임스페이스 `PaintWorkshop`, asmdef 없음 |
| UI | 레거시 uGUI `Text`, 기존 Input Manager |
| 화면 | 세로 1080×1920 |
| 빌드 대상 | Android APK |
| 저장소 | GitHub 비공개 저장소 `Lsh6831/paint-workshop`, 브랜치 `main` |
| 로컬 경로 | `D:\Unity\paint-workshop` |
| 개발 기간 | 2026-12-10 12:00~18:00 (6시간 집중 개발) |

## 프로젝트 구조

게임 로직은 `PaintGame` 한 클래스를 기능별 partial 파일로 나눴고, 씬을 만들고 고치는 일은 전부 `Assets/Game/Editor`의 스크립트가 맡는다.

| 경로 | 내용 |
| --- | --- |
| `Assets/Game/Scenes/Main.unity` | 유일한 게임 씬 |
| `Assets/Game/Scripts/` | 런타임 스크립트 16개 |
| `Assets/Game/Editor/` | 씬 생성·갱신, 개발 도구, 빌드 스크립트 11개 |
| `Assets/Game/Art/UI/` | 내비·사이드 아이콘, 랭크 엠블럼, 공방 배경 |
| `docs/` | 레벨 설계, UI 참고, 스크린샷, 아트 원본 |
| `tools/` | 유니티 밖 컴파일 스크립트, 밸런스 시뮬레이터 |
| `Builds/` | APK 출력 (git 제외) |

### 런타임 스크립트

| 파일 | 줄 | 역할 |
| --- | --: | --- |
| `PaintGame.cs` | 895 | 판, 칸, 도구, 스킬, 물감 경제의 중심 |
| `PaintGame.Windows.cs` | 494 | 창 열기·닫기, 미션, 연구, 부스터, 작업실, 상점 |
| `PaintGame.Progression.cs` | 299 | 그림 해금, 랭크업, 환생, 예술혼 |
| `PaintGame.Hits.cs` | 214 | 타격, 치명타, 타격 숫자 합산 |
| `PaintGame.Brush.cs` | 185 | 붓 드래그로 한 줄 칠하기 |
| `PaintGame.Persistence.cs` | 158 | 저장·불러오기, 오프라인 보상 |
| `PaintGame.Tutorial.cs` | 133 | 단계별 말풍선 안내 |
| `PaintGame.CombatUI.cs` | 110 | 초당 물감, 버프 알약 |
| `PaintGame.Celebration.cs` | 104 | 완성 연출, 별, 자동 다시 칠하기 |
| `PaintBalance.cs` | 104 | 밸런스 수치 (인스펙터에서 수정) |
| `Tile.cs`, `Drop.cs` | 75, 19 | 칸, 물방울 |
| `ToolData.cs`, `PictureData.cs` | 23, 31 | 도구·그림 ScriptableObject |
| `ToolCardView.cs`, `SkillButtonView.cs` | 18, 14 | 목록 카드, 스킬 버튼 참조 묶음 |

### 에디터 스크립트

| 파일 | 역할 |
| --- | --- |
| `SceneBuilder.cs` | Main 씬 전체를 새로 생성 (덮어쓰기) |
| `SceneUpgrader.cs` | 기존 씬에 빠진 오브젝트만 추가 |
| `WorkshopScene*.cs` | 창, 내비, 꾸밈, 아이콘·엠블럼·배경 적용 |
| `ProgressionScene.cs`, `FieldPictures.cs` | 랭크·환생 UI, 그림 에셋 생성 |
| `DevTools.cs` | 파일 기반 명령 큐 (자동 테스트·캡처) |
| `BuildTools.cs` | Android APK 빌드 메뉴 |
| `OpenMainScene.cs` | Main 씬 자동 열기, 저장 데이터 지우기 |
| `UiIconImporter.cs` | `Art/UI` PNG를 스프라이트로 자동 설정 |

## 런타임 아키텍처

런타임은 `PaintGame` MonoBehaviour 하나가 판·경제·창·저장을 모두 맡고, 수치는 `PaintBalance`, 도구·그림은 ScriptableObject 에셋에서 읽는다. 파일은 기능별 partial로 나눴어 한 기능을 고칠 때 한 파일만 보면 된다.

![아키텍처 · 에디터 3종과 런타임 6개 묶음](images/architecture.png)

에디터 스크립트는 빌드에 포함되지 않는다. 씬에 남는 것은 생성된 오브젝트와 `PaintGame`의 참조 필드뿐이다.

### 핵심 흐름

1. 물방울·붓·스킬이 칸(`Tile`)을 때린다 (`Hits`, `Brush`).
2. 치명타와 황금 칸 배수를 적용해 피해와 물감을 계산하고, 타격 숫자를 0.15초 단위로 합산해 띄운다.
3. 칸이 다 칠해지면 완성 연출과 별·보너스를 주고 자동으로 다시 칠한다 (`Celebration`).
4. 구매·해금·랭크업·환생은 `Progression`이 처리하고, 변경마다 `Persistence`가 저장한다.

## 씬·UI 구성

씬은 손으로 만들지 않고 메뉴 한 번으로 생성·갱신한다. 생성된 오브젝트는 Hierarchy에서 직접 수정할 수 있고, 갱신 메뉴는 이미 있는 오브젝트를 덮어쓰지 않는다.

### Paint Workshop 메뉴

| 메뉴 | 동작 |
| --- | --- |
| Main 씬 다시 만들기 (덮어쓰기) | 씬 전체를 처음부터 생성. 수동 수정이 사라짐 |
| 씬에 새 기능 오브젝트 추가 | 빠진 오브젝트만 추가하고 아이콘·엠블럼·배경을 다시 적용 |
| Main 씬 열기 | Main 씬을 열음. 빈 씬으로 켜지면 자동으로 열림 |
| 저장 데이터 지우기 | 플레이를 멈추고 저장 키 v1\~v9를 삭제 |
| 게임 화면 세로 1080×1920 | Game 뷰 해상도 설정 |
| Android APK 빌드 | 씬 갱신 후 APK 빌드 |

### 창 시스템

창은 `rank`, `mission`, `workshop`, `shop`, `gallery`, `settings`, `field` 7개이고 한 번에 하나만 열린다. 하단 내비 5개와 사이드 아이콘은 `windowLinks` 배열로 창과 연결된다. 랭크업·환생은 확인 창을 거친다.

### 아트 적용

- `Assets/Game/Art/UI/`에 PNG를 넣으면 `UiIconImporter`가 Sprite(PPU 256, 알파 투명, 밉맵 없음)로 설정한다.
- 갱신 메뉴가 이름으로 찾아 붙인다: `nav_*`, `side_*`, `rank_0`\~`rank_4`, `bg_atelier`.
- 파일이 없으면 기본 도형을 그대로 쓴다. 이미지를 교체할 때는 같은 이름으로 덮어쓰고 갱신 메뉴를 다시 실행한다.

### 저장 형식

진행은 `PlayerPrefs` 키 `PaintWorkshop.Progress.v2`에 `JsonUtility` JSON으로 저장한다. 물감, 랭크, 영감·예술혼, 도구 레벨, 그림 별, 미션 진행, 부스터 시각, 저장 시각이 들어간다. 다시 켜거나 앱이 돌아오면 저장 시각과 비교해 60초 이상 비운 만큼 오프라인 물감을 준다(최대 8시간, 상점으로 연장).

## 개발 도구

에디터가 켜진 상태에서 텍스트 파일에 명령을 적으면 `DevTools`가 순서대로 실행한다. 이 큐로 플레이, 붓질, 창 열기, 캡처, 빌드까지 손을 대지 않고 검증한다.

- 요청 파일: `Temp/paint_request.txt` (한 줄에 명령 하나)
- 결과 로그: `Logs/paint_devtools.log` (`ok` / `ERROR` 줄)
- Unity는 실행할 때 `Temp`를 비우므로 에디터가 뜬 뒤에 요청을 쓴다.
- 에디터가 백그라운드에 있어도 플레이가 멈추지 않도록 `runInBackground`를 켠다.

### 명령

| 분류 | 명령 |
| --- | --- |
| 에디터 | `refresh`, `save`, `menu:<메뉴 경로>`, `portrait`, `build:apk` |
| 플레이 | `play`, `stop`, `wait:<초>`, `speed:<배>` |
| 진행 조작 | `money:<값>`, `pic:<n>`, `unlock:<n>`, `clear`, `rankup`, `prestige`, `confirm` |
| 입력 | `skill:<n>`, `tab:<n>`, `stroke:<행0>,<열0>,<행1>,<열1>`, `click:<경로>` |
| 창 | `win:<이름>`, `closewin` |
| 확인 | `shot:<png 경로>`, `dump:ui` |

예시: 저장 초기화 → 씬 갱신 → 플레이 → 붓질 → 랭크 창 캡처.

```
menu:Paint Workshop/저장 데이터 지우기
menu:Paint Workshop/씬에 새 기능 오브젝트 추가
save
play
wait:4
stroke:2,0,2,7
win:rank
shot:D:/Unity/paint-shot1.png
stop
```

### 유니티 밖 컴파일

`tools/Compile-Paint.ps1`은 에디터를 열지 않고 런타임과 에디터 코드를 컴파일해 오류 수를 알려 준다. 정상이면 `Runtime and Editor compiled with 0 errors.`를 출력한다. 밸런스 시뮬레이터는 `tools/sim/Run-PaintSim.ps1`로 실행한다.

## 빌드와 배포

APK는 메뉴 **Paint Workshop → Android APK 빌드** 또는 명령 `build:apk`로 만든다. 빌드 전에 씬 갱신을 실행하고, 결과는 `Logs/paint_build.txt`에 남는다.

| 빌드 | 시각 (2026-12-10) | 크기 | 결과 | 파일 |
| --- | --- | --: | --- | --- |
| 제출본 | 18:54 | 47,066,176 B | Succeeded, 오류 0 | `Builds/PaintWorkshop_final_1854.apk` |
| 중간 점검 | 16:34 | 44,183,248 B | Succeeded, 오류 0 | `Builds/PaintWorkshop_temp_1634.apk` |

마지막 빌드는 항상 `Builds/PaintWorkshop.apk`에도 있다. `Builds/`와 Android 빌드 임시 폴더 `.utmp/`는 `.gitignore`로 저장소에서 제외한다.

### 배포 전 확인

- [ ] 실기기에 `adb install`로 설치 (현재 연결된 기기 없음)
- [ ] 터치로 붓질·창·버튼 동작 확인
- [ ] 앱 아이콘과 패키지 이름 확인
- [ ] 스토어 배포 시 서명 키와 AAB 빌드 설정

## 알려진 제약과 향후 계획

### 제약

| 제약 | 영향 | 대응 |
| --- | --- | --- |
| 디스크에서 `Main.unity`를 바꾸면 에디터가 "외부 수정" 창을 띄움 | 자동 명령이 멈춤 | Reload를 누른 뒤 다시 실행 |
| 갱신 메뉴는 이미 있는 오브젝트를 건너뜀 | 기존 레이아웃 변경은 반영 안 됨 | 항상 도는 Refresh 단계에 추가하거나 씬을 다시 만듦 |
| 저장 키 버전을 올리면 이전 진행이 사라짐 | 테스터 진행 초기화 | 변환 코드 없이 초기화 (프로토타입) |
| 레거시 UI `Text` | 폰트 품질·외곽선 제한 | 정식 개발 시 TextMeshPro로 교체 검토 |
| UI 겹침 순서가 하이어라키 순서에 의존 | 창·토스트가 가려질 수 있음 | 정식 버전에서 레이어별 Canvas로 순서 고정 |

### 향후 계획

- **UI 겹침 순서 체계화**: 레이어별 Canvas(L00 배경 ~ L80 알림)로 앞뒤 순서를 고정하고, 겹침을 자동으로 검사하는 개발 명령을 추가한다.
- **장기 접속 시스템**: 작업실 생산 확장, 저금통, 7일 출석 선물, 별 목표 보상
- **출시 준비**: 실기기 검증과 성능 측정, 서명 키와 AAB 빌드

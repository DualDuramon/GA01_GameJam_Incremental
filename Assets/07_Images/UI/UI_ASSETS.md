# UI 에셋

1920×1080 배치의 2배 크기로 만들었다(`bg_login` 제외). 타이틀 로고 외에는 텍스트가 없다. 아이콘은 256×256이다.
Unity 임포트 설정은 하지 않았다. 사용할 때 아래처럼 설정한다.

1. Texture Type: `Sprite (2D and UI)`
2. **Pixels Per Unit: 200** (Canvas Scaler 1920×1080, Reference Pixels Per Unit 100 기준). 기본값 100으로 두면 테두리와 모서리가 두 배로 두껍게 나온다.
3. Sprite Editor의 Border에 아래 L/R/T/B 값을 입력하고, Image Type을 `Sliced`로 쓴다.

- **양방향**: 가로와 세로 모두 늘릴 수 있다.
- **가로만**: 원본 높이 그대로 쓰고 폭만 바꾼다. 높이도 바꾸려면 RectTransform 높이를 바꾸고 Image의 Pixels Per Unit Multiplier를 (원본 표시 높이 ÷ 원하는 높이)로 맞춘다. 예: `gauge_frame`은 PPU 200에서 높이 38이므로, 31로 쓰려면 약 1.23.

## Frames/ — 프레임 (9슬라이스)

| 파일 | 크기 | border L/R/T/B | 늘리기 | 용도 |
| --- | --- | --- | --- | --- |
| `frame_panel_login` | 512×512 | 102 / 102 / 102 / 102 | 양방향 | 로그인·회원가입 패널 |
| `frame_input` | 320×122 | 24 / 24 / 24 / 24 | 양방향 | 입력창 |
| `frame_input_label` | 240×114 | 22 / 0 / 22 / 22 | 양방향 | 입력창 왼쪽 라벨 영역 |
| `btn_gold` | 480×155 | 64 / 64 / 0 / 0 | 가로만 | 로그인하고 시작 / 가입하기 |
| `btn_icon_octagon` | 129×129 | 42 / 42 / 42 / 42 | 양방향 | 로그인 화면 사운드·설정 버튼 틀 |
| `btn_icon_square` | 124×124 | 30 / 30 / 30 / 30 | 양방향 | 인게임 일시정지·설정 버튼 틀 |
| `btn_boss` | 538×125 | 32 / 32 / 0 / 0 | 가로만 | 보스와 싸우기 |
| `banner_resource` | 466×102 | 28 / 28 / 28 / 28 | 양방향 | 경험치·Jam·해골 수 배너 |
| `bar_upgrade` | 512×384 | 22 / 22 / 22 / 22 | 양방향 | 하단 강화 바 바탕 |
| `card_upgrade` | 414×350 | 24 / 24 / 24 / 24 | 양방향 | 강화 카드 배너 |
| `banner_cost` | 334×64 | 34 / 34 / 0 / 0 | 가로만 | 강화 카드의 경험치 비용 배너 |
| `gauge_frame` | 512×76 | 38 / 38 / 0 / 0 | 가로만 | 게이지 바탕 |
| `gauge_fill_white` | 512×69 | 34 / 34 / 0 / 0 | 가로만 | 게이지 채움 공용. 색은 Image Color로 지정 |
| `frame_warrior` | 134×134 | 24 / 24 / 24 / 24 | 양방향 | 전사 얼굴 틀 |
| `banner_warrior` | 300×102 | 28 / 28 / 28 / 28 | 양방향 | 전사 이름 배너 |
| `btn_boss_disabled` | 538×125 | 32 / 32 / 0 / 0 | 가로만 | 보스전 진행 중 / 도전 잠김 |
## Composite/ — 합성본

| 파일 | 크기 | border L/R/T/B | 늘리기 | 용도 |
| --- | --- | --- | --- | --- |
| `warrior_icon` | 134×134 | - | 안 함 | 전사 UI: 아이콘만 |
| `warrior_icon_banner` | 430×134 | 150 / 30 / 0 / 0 | 가로만 | 전사 UI: 아이콘 + 배너 |

## Ornaments/ — 장식 (늘리지 않음)

| 파일 | 크기 | 용도 |
| --- | --- | --- |
| `orn_panel_star` | 114×114 | 패널 상하 중앙 별 |
| `orn_button_sparkle` | 65×66 | 금색 버튼 좌우 반짝이 |
| `orn_title_divider` | 234×34 | 회원가입 제목 왼쪽 구분선 (오른쪽은 좌우 반전) |

## Icons/ — 아이콘 (늘리지 않음)

| 파일 | 크기 | 용도 |
| --- | --- | --- |
| `icon_book` | 256×256 | 마법서 |
| `icon_bow` | 256×256 | 궁수 |
| `icon_crown` | 256×256 | 보스 버튼 왕관 |
| `icon_exp` | 256×256 | 경험치 |
| `icon_flame` | 256×256 | 피해량 강화 |
| `icon_jam` | 256×256 | Jam |
| `icon_meteor` | 256×256 | 마법 단계 |
| `icon_swords` | 256×256 | 전사 |
| `portrait_warrior` | 256×256 | 전사 초상화 |
| `icon_arrow_left` | 256×256 | 전사 방향 표시용 왼쪽 화살표 |
| `icon_back` | 256×256 | 뒤로가기 |
| `icon_eye` | 256×256 | 비밀번호 보기 |
| `icon_gear` | 256×256 | 설정 |
| `icon_lock` | 256×256 | 비밀번호 |
| `icon_mail` | 256×256 | 이메일 |
| `icon_pause` | 256×256 | 일시정지 |
| `icon_sound` | 256×256 | 사운드 |

## Login/ — 로그인 화면 (늘리지 않음)

| 파일 | 크기 | 용도 |
| --- | --- | --- |
| `bg_login` | 1344×756 | 로그인·회원가입 배경. 16:9 전체 화면으로 채운다(1920×1080 기준 약 1.43배 확대) |
| `logo_title` | 1819×783 | 게임 타이틀 "절벽 마법사"(모자·밑줄 별 장식 포함). 1920×1080 기준 폭 약 700, 위쪽 여백 약 40 |

## 레이어 순서 (아래 → 위)

- 로그인 화면: `bg_login` → `logo_title` → 로그인 패널 → 입력창·금색 버튼
- 강화 카드: `bar_upgrade` → `card_upgrade` → `icon_*` → `banner_cost`
- 입력창: `frame_input` → `frame_input_label`(테두리 안쪽으로 원본 픽셀 기준 약 4px 들여서 배치) → 아이콘
- 로그인 패널: `frame_panel_login` → `orn_panel_star` 2개
- 금색 버튼: `btn_gold` → `orn_button_sparkle` 2개
- 게이지: `gauge_frame` → `gauge_fill_*`(원본 픽셀 기준 안쪽으로 약 4px 들여서 배치)
- 전사 UI를 직접 조립할 때: `banner_warrior` → `frame_warrior` → `portrait_warrior`

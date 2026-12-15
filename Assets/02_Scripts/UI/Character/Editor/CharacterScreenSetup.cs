#if UNITY_EDITOR
using TMPro;
using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

public static class CharacterScreenSetup
{
    // 씬 경로
    private const string SCENE_PATH = "Assets/01_Scenes/00_Tilte_Scene.unity";
    // 아래 막대 경로
    private const string BOTTOM_BAR_PATH = "Assets/03_Prefabs/UI/BottomBar.prefab";
    // 무속성 속성 경로
    private const string NEUTRAL_ELEMENT_PATH = "Assets/04_Arts/00_Image/UI/Etc/Etc_Sheet_0.png";
    // 속성 경로
    private const string ELEMENT_PATH = "Assets/04_Arts/00_Image/UI/Etc/Etc_Sheet_1.png";
    // ETC 경로
    private const string ETC_PATH = "Assets/04_Arts/00_Image/UI/Etc/Etc_Sheet_2.png";
    // DIGIT 경로
    private const string DIGIT_PATH = "Assets/04_Arts/00_Image/UI/Icon/Icon_Sheet_0.png";
    // 아이콘 경로
    private const string ICON_PATH = "Assets/04_Arts/00_Image/UI/Icon/Icon_Sheet_2.png";
    // INK 색상
    private static readonly Color INK = new(0.20f, 0.10f, 0.05f, 1f);
    // 패널 색상
    private static readonly Color PANEL = new(0.92f, 0.81f, 0.61f, 1f);
    // DARK 색상
    private static readonly Color DARK = new(0.12f, 0.14f, 0.17f, 1f);

    // 초기 화면을 씬에 직렬화한다. 사용자가 편집한 화면을
    // 다시 덮어쓰지 않는다.
    // 캐릭터 화면 설정 구성
    [MenuItem("Tools/First Ninja/Create Character Screen")]
    public static void Build()
    {
        // 씬
        Scene scene = EditorSceneManager.OpenScene(SCENE_PATH);
        // 루트 트랜스폼
        Transform root = Find(scene, "Character_Window");
        // 루트 컴포넌트 조회 다름 빈 참조 확인
        if (root.GetComponent<CharacterWindow>() != null)
        {
            // 오류를 예외로 전달
            throw new InvalidOperationException("캐릭터 화면이 이미 있습니다. 기존 계층에서 직접 수정해 주세요.");
        }

        // 아래 막대
        GameObject bottomBar = AssetDatabase.LoadAssetAtPath<GameObject>(BOTTOM_BAR_PATH);
        // 아래 막대 같음 빈 참조 확인
        if (bottomBar == null)
        {
            // 오류를 예외로 전달
            throw new InvalidOperationException($"하단바 프리팹을 찾을 수 없습니다. {BOTTOM_BAR_PATH}");
        }

        // 로비 트랜스폼
        Transform lobby = Find(scene, "Lobby_Window");
        // pop Ups 트랜스폼
        Transform popUps = Find(scene, "PopUpManager");
        // Immediate 제거
        Object.DestroyImmediate(root.GetComponent<Image>());
        // 창
        CharacterWindow window = root.gameObject.AddComponent<CharacterWindow>();
        // 이미지
        Image("Background", root, 0, 0, 1, 1, Color.white,
            // 스프라이트 인수 전달
            Sprite("Assets/04_Arts/00_Image/Background/Lobby/BG_Character.png"));

        // 위 트랜스폼
        Transform top = Object.Instantiate(lobby.Find("TopBar"), root);
        // 위 이름에 문자열 설정
        top.name = "TopBar";
        // 금자
        TextMeshProUGUI gold = ReplaceAmount(top, "GeumjaAmount");
        // 은자
        TextMeshProUGUI silver = ReplaceAmount(top, "EunjaAmount");
        // 설정
        Button settings = FindBelow(top, "SettingsButton").GetComponent<Button>();
        // 설정 시점 클릭에 버튼 버튼 Clicked 이벤트 생성
        // 설정
        settings.onClick = new Button.ButtonClickedEvent();
        // Persistent 리스너 추가
        UnityEventTools.AddPersistentListener(settings.onClick, window.OpenSettings);

        // 프리팹 생성
        PrefabUtility.InstantiatePrefab(bottomBar, root);

        // detail
        CharacterDetailView detail = BuildDetail(root, "EquippedCharacter", .04f, .47f, .96f, .85f);
        // presentations 배열
        CharacterPresentation[] presentations = BuildPresentations();
        // 인벤토리 트랜스폼
        Transform inventory = Rect("Inventory", root, .045f, .14f, .955f, .43f);
        // 슬롯목록
        CharacterInventorySlot[] slots = new CharacterInventorySlot[presentations.Length];
        // 반복인덱스 미만 슬롯목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < slots.Length; i++)
        {
            // 왼쪽
            float left = (i % 5) * .20f;
            // 아래 세로
            float bottomY = i < 5 ? .51f : .02f;
            // 슬롯
            Image slot = Image($"CharacterSlot_{i + 1}", inventory, left + .01f, bottomY, left + .19f, bottomY + .46f, DARK);
            // 슬롯 raycast 대상에 참 설정
            slot.raycastTarget = true;
            // 버튼
            Button button = slot.gameObject.AddComponent<Button>();
            // 버튼 대상 Graphic에 슬롯 설정
            button.targetGraphic = slot;
            // 컴포넌트 추가 결과
            CharacterInventorySlot item = slot.gameObject.AddComponent<CharacterInventorySlot>();
            // 초상화
            Image portrait = Image("Portrait", slot.transform, .06f, .25f, .94f, .95f, Color.white, presentations[i].Portrait);
            // 초상화 preserve 화면비에 참 설정
            portrait.preserveAspect = true;
            // 문구
            TextMeshProUGUI label = Label("NameLevel", slot.transform, .02f, .01f, .98f, .28f, "", 25, Color.white);
            // 문구 정렬방식에 문구 정렬방식 Options 위 설정
            label.alignment = TextAlignmentOptions.Top;
            // 레벨
            CharacterLevelView level = BuildLevel(label.transform, .18f, 0f, .82f, .53f);
            // 잠금
            TextMeshProUGUI locked = Label("Locked", slot.transform, .16f, .48f, .84f, .70f, "잠금", 26, Color.white);
            // 장착된
            TextMeshProUGUI equipped = Label("Equipped", slot.transform, .02f, .78f, .98f, .99f, "장착 중", 24, new Color(1f, .85f, .3f));
            // 설정
            Set(item, "_portrait", portrait, "_label", label, "_level", level, "_lock", locked.gameObject, "_equipped", equipped.gameObject, "_button", button);
            UnityEventTools.AddPersistentListener(button.onClick, item.OpenCharacter);
            // 슬롯목록 항목에 아이템 설정
            slots[i] = item;
        }

        // 모달 트랜스폼
        Transform modal = Overlay("Character_PopUp", popUps);
        // 팝업
        CharacterPopUp popup = modal.gameObject.AddComponent<CharacterPopUp>();
        // info
        Image info = Image("CharacterInfoPanel", modal, .06f, .12f, .94f, .88f, PANEL);
        // info Detail
        CharacterDetailView infoDetail = BuildDetail(info.transform, "CharacterDetail", .03f, .23f, .97f, .92f);
        // info 닫기
        Button infoClose = Button("Close", info.transform, .85f, .92f, .98f, .99f, "닫기");
        // Persistent 리스너 추가
        UnityEventTools.AddPersistentListener(infoClose.onClick, popup.Close);
        // 장착
        Button equip = Button("Equip", info.transform, .32f, .12f, .68f, .21f, "장착");
        // Persistent 리스너 추가
        UnityEventTools.AddPersistentListener(equip.onClick, popup.EquipCharacter);
        // 성장 배열
        Button[] growth = new Button[3];
        // 성장 이름목록
        string[] growthNames = { "레벨업", "성급업", "등급업" };
        // 반복인덱스 미만 성장 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < growth.Length; i++)
        {
            // 성장 항목에 버튼 설정
            growth[i] = Button($"Growth_{i}", info.transform, .04f + i * .32f, .025f, .32f + i * .32f, .105f, growthNames[i]);
            // Int Persistent 리스너 추가
            UnityEventTools.AddIntPersistentListener(growth[i].onClick, popup.RequestGrowth, i);
        }

        // 스킬 오버레이 트랜스폼
        Transform skillOverlay = Overlay("SkillOverlay", modal);
        // 스킬
        Image skill = Image("SkillPanel", skillOverlay, .10f, .24f, .90f, .76f, PANEL);
        // 스킬 제목
        TextMeshProUGUI skillTitle = Label("Title", skill.transform, .05f, .84f, .80f, .96f, "스킬", 38, INK);
        // 스킬 아이콘
        Image skillIcon = Image("Icon", skill.transform, .37f, .61f, .63f, .83f, Color.white);
        // 스킬 아이콘 preserve 화면비에 참 설정
        skillIcon.preserveAspect = true;
        // 스킬 설명
        TextMeshProUGUI skillDescription = Label("Description", skill.transform, .07f, .11f, .93f, .58f, "", 30, INK);
        // 스킬 닫기
        Button skillClose = Button("Close", skill.transform, .78f, .86f, .97f, .97f, "닫기");
        // Persistent 리스너 추가
        UnityEventTools.AddPersistentListener(skillClose.onClick, popup.CloseSkill);

        // 설정
        CharacterGrowthControls growthControls = info.gameObject.AddComponent<CharacterGrowthControls>();
        CharacterSkillView skillView = skillOverlay.gameObject.AddComponent<CharacterSkillView>();
        CharacterEquipButton equipButton = equip.gameObject.AddComponent<CharacterEquipButton>();
        Set(popup, "_window", window, "_infoPanel", info.gameObject, "_detail", infoDetail,
            "_growth", growthControls, "_skill", skillView, "_equipButton", equipButton);
        Set(skillView, "_skillPanel", skillOverlay.gameObject, "_skillTitle", skillTitle,
            "_skillDescription", skillDescription, "_skillIcon", skillIcon);
        Set(equipButton, "_equip", equip);
        Set(growthControls, "_silverIcon", FindBelow(top, "EunjaIcon").GetComponent<Image>().sprite,
            "_goldIcon", FindBelow(top, "GeumjaIcon").GetComponent<Image>().sprite);
        SetArray(growthControls, "_fragmentIcons", Enumerable.Range(34, 6).Select(Icon).ToArray());
        SetArray(growthControls, "_stoneIcons", Enumerable.Range(40, 6).Select(Icon).ToArray());
        SetArray(growthControls, "_growthButtons", growth);
        // 게임 객체 비활성화
        skillOverlay.gameObject.SetActive(false);
        // 게임 객체 비활성화
        modal.gameObject.SetActive(false);

        // 설정 모달 트랜스폼
        Transform settingsModal = BuildSettings(popUps);
        // 매니저
        PopUpManager manager = popUps.GetComponent<PopUpManager>();
        // 매니저 데이터
        SerializedObject managerData = new(manager);
        // pop 위 배열
        SerializedProperty popUpArray = managerData.FindProperty("_popUps");
        // pop 위 배열 배열 크기에 Pop 위 유형 최대 타입
        // 변환 설정
        popUpArray.arraySize = (int)PopUpType.Max;
        // 객체 Reference 값에 설정 모달 게임 객체 설정
        popUpArray.GetArrayElementAtIndex((int)PopUpType.Settings).objectReferenceValue = settingsModal.gameObject;
        // 객체 Reference 값에 모달 게임 객체 설정
        popUpArray.GetArrayElementAtIndex((int)PopUpType.Character).objectReferenceValue = modal.gameObject;
        // Modified Properties Without
        // Undo 적용
        managerData.ApplyModifiedPropertiesWithoutUndo();

        // 설정
        CharacterInventoryView inventoryView = inventory.gameObject.AddComponent<CharacterInventoryView>();
        Set(window, "_detail", detail, "_characterPopUp", popup, "_inventory", inventoryView);
        SetArray(inventoryView, "_slots", slots);
        SetPresentations(window, presentations);
        Set(top.GetComponent<CurrencyTopBar>(), "_silver", silver, "_gold", gold);
        LobbyCharacterDisplay lobbyDisplay = lobby.GetComponentInChildren<LobbyCharacterDisplay>(true);
        Set(lobbyDisplay, "_characterWindow", window);

        // 표식 씬 Dirty
        EditorSceneManager.MarkSceneDirty(scene);
        // 씬 저장
        EditorSceneManager.SaveScene(scene);
        // 에셋목록 저장
        AssetDatabase.SaveAssets();
        // Log 디버그
        Debug.Log("CHARACTER_SCREEN_BUILD_OK");
    }

    /// <summary>
    /// Presentations 구성
    /// </summary>
    /// <returns>
    /// Presentations 구성 결과
    /// </returns>
    private static CharacterPresentation[] BuildPresentations()
    {
        // elements 배열
        string[] elements = { "Non", "Fire", "Water", "Wood", "Earth", "Wind" };
        // icons 배열
        int[][] icons = { new[] { 9, 10, 11, 12 }, new[] { 13, 14, 11, 16 }, new[] { 17, 18, 11, 20 },
            // 배열 생성 계산
            new[] { 21, 22, 11, 24 }, new[] { 25, 26, 11, 28 }, new[] { 29, 30, 11, 32 } };
        // 이름목록
        string[][] names = { new[] { "검격", "무심의 수련", "무심의 경지", "진기폭발" },
            // 배열 생성 계산
            new[] { "불씨 감각", "화염 인술", "극의 : 청화", "유성낙화" },
            // 배열 생성 계산
            new[] { "잔물결", "물의 흐름", "수룡타", "창해범람" },
            // 배열 생성 계산
            new[] { "새싹의 생기", "숲의 친화", "세계수의 가호", "가시만개" },
            // 배열 생성 계산
            new[] { "강한 의지", "대지의 기운", "대지의 분노", "대지붕괴" },
            // 배열 생성 계산
            new[] { "풍압", "순풍", "풍아일체", "폭풍승천" } };
        // 결과 배열
        CharacterPresentation[] result = new CharacterPresentation[elements.Length];
        // 반복인덱스 미만 결과 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < result.Length; i++)
        {
            // 이름
            string name = elements[i];
            // 결과 항목에 캐릭터 표시 생성 설정
            result[i] = new CharacterPresentation
            {
                // 캐릭터 ID 계산
                CharacterId = i + 1,
                // 초상화 계산
                // 값 입력
                Portrait = AssetDatabase.LoadAllAssetsAtPath($"Assets/04_Arts/00_Image/Character/{name}_Ninja/{name}_Select_Idle.png").OfType<Sprite>().OrderBy(value => value.name, StringComparer.Ordinal).First(),
                // 컨트롤러 계산
                Controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>($"Assets/07_Animations/Character/{name}_Ninja/{name}_Ninja_Lobby.controller"),
                // 스킬 이름목록 계산
                SkillNames = names[i],
                // 스킬 Icons 계산
                SkillIcons = icons[i].Select(Icon).ToArray()
            // 이어진 식을 마무리
            };
        }
        // 결과 반환
        return result;
    }

    /// <summary>
    /// 상세 구성
    /// </summary>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="x0">
    /// 가로 0
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="x1">
    /// 가로 1
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    /// <returns>
    /// 상세 구성 결과
    /// </returns>
    private static CharacterDetailView BuildDetail(Transform parent, string name, float x0, float y0, float x1, float y1)
    {
        // 루트 트랜스폼
        Transform root = Rect(name, parent, x0, y0, x1, y1);
        // 표시객체
        CharacterDetailView view = root.gameObject.AddComponent<CharacterDetailView>();
        // 초상화
        Image portrait = Image("AnimatedCharacter", root, .0f, .10f, .43f, .87f, Color.white);
        // 초상화 preserve 화면비에 참 설정
        portrait.preserveAspect = true;
        // 애니메이터
        Animator animator = portrait.gameObject.AddComponent<Animator>();
        // 애니메이터 갱신 모드에 애니메이터 갱신 모드
        // Unscaled 시간 설정
        animator.updateMode = AnimatorUpdateMode.UnscaledTime;
        // 제목
        TextMeshProUGUI title = Label("Name", root, .03f, .87f, .95f, 1f, "캐릭터", 38, INK);
        // badges 트랜스폼
        Transform badges = Rect("RankLevelElement", root, .43f, .73f, .99f, .87f);
        // elements 배열
        Sprite[] elements = new[]
        {
            // Sheet 스프라이트 계산
            SheetSprite(NEUTRAL_ELEMENT_PATH, 25), SheetSprite(ELEMENT_PATH, 46),
            // Sheet 스프라이트 계산
            SheetSprite(ELEMENT_PATH, 47), SheetSprite(ELEMENT_PATH, 48),
            // Sheet 스프라이트 계산
            SheetSprite(ELEMENT_PATH, 49), SheetSprite(ELEMENT_PATH, 50)
        // 이어진 식을 마무리
        };
        // 속성
        Image element = Badge("Element", badges, .78f, .18f, .99f, .82f, elements[0]);
        // ranks 배열
        // 인덱스 입력
        Sprite[] ranks = Enumerable.Range(5, 4).Select(index => SheetSprite(ETC_PATH, index)).ToArray();
        // 순위
        Image rank = Badge("Rank", badges, .10f, .18f, .24f, .82f, ranks[0]);
        // 레벨
        CharacterLevelView level = BuildLevel(badges, .30f, .18f, .70f, .82f);
        // 성급 트랜스폼
        Transform stars = Rect("Stars", root, .43f, .61f, .99f, .73f);
        // 빈값 성급 스프라이트
        Sprite emptyStar = Icon(8);
        // filled 성급 스프라이트
        Sprite filledStar = Icon(7);
        // 성급 Images 배열
        Image[] starImages = new Image[5];
        // 반복인덱스 미만 성급 Images 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < starImages.Length; i++)
        {
            // 왼쪽
            float left = .125f + .15f * i;
            // 성급 Images 항목에 Badge 설정
            starImages[i] = Badge($"Star_{i + 1}", stars, left, .12f, left + .15f, .88f, emptyStar);
        }
        // 스탯목록
        TextMeshProUGUI[] stats = new TextMeshProUGUI[3];
        // 반복인덱스 미만 스탯목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < stats.Length; i++)
        {
            // 아래
            float bottom = .49f - .12f * i;
            // preserve 화면비에 참 설정
            Image("StatIcon_" + i, root, .43f, bottom, .51f, bottom + .10f, Color.white, Icon(4 + i)).preserveAspect = true;
            // 이미지 결과
            Image row = Image("StatRow_" + i, root, .53f, bottom, .98f, bottom + .10f, DARK);
            // 스탯목록 항목에 문구 설정
            stats[i] = Label("Value", row.transform, .03f, .02f, .97f, .98f, "", 30, Color.white);
        }

        // 스킬목록
        Button[] skills = new Button[4];
        // 스킬 Icons 배열
        Image[] skillIcons = new Image[4];
        // locks 배열
        GameObject[] locks = new GameObject[4];
        // 반복인덱스 미만 스킬목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < skills.Length; i++)
        {
            // 왼쪽
            float left = .43f + .14f * i;
            // 스킬목록 항목에 버튼 설정
            skills[i] = Button("Skill_" + i, root, left, .06f, left + .12f, .22f, "");
            // 스킬 Icons 항목에 이미지 설정
            skillIcons[i] = Image("Icon", skills[i].transform, .07f, .08f, .93f, .94f, Color.white);
            // 스킬 Icons 항목 preserve 화면비에 참 설정
            skillIcons[i].preserveAspect = true;
            // 잠금
            Image locked = Image("Lock", skills[i].transform, .02f, .02f, .98f, .98f, new Color(0, 0, 0, .65f));
            // 문구
            Label("Label", locked.transform, .02f, .10f, .98f, .90f, "잠금", 22, Color.white);
            // locks 항목에 잠금 게임 객체 설정
            locks[i] = locked.gameObject;
        }
        // 설정
        Set(view, "_animator", animator, "_name", title, "_element", element, "_rank", rank, "_level", level,
            // 문자열 인수 전달
            "_emptyStar", emptyStar, "_filledStar", filledStar);
        // 배열 설정
        SetArray(view, "_elementSprites", elements);
        // 배열 설정
        SetArray(view, "_rankSprites", ranks);
        // 배열 설정
        SetArray(view, "_starImages", starImages);
        // 배열 설정
        SetArray(view, "_stats", stats);
        // 배열 설정
        SetArray(view, "_skills", skills);
        for (int i = 0; i < skills.Length; i++)
        {
            UnityEventTools.AddIntPersistentListener(skills[i].onClick, view.ShowSkill, i);
        }
        // 배열 설정
        SetArray(view, "_skillIcons", skillIcons);
        // 배열 설정
        SetArray(view, "_locks", locks);
        // 표시객체 반환
        return view;
    }

    /// <summary>
    /// 레벨 구성
    /// </summary>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="x0">
    /// 가로 0
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="x1">
    /// 가로 1
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    /// <returns>
    /// 레벨 구성 결과
    /// </returns>
    private static CharacterLevelView BuildLevel(Transform parent, float x0, float y0, float x1, float y1)
    {
        // 사각영역 결과
        Transform row = Rect("Level", parent, x0, y0, x1, y1);
        // 표시객체
        CharacterLevelView view = row.gameObject.AddComponent<CharacterLevelView>();
        // digit 스프라이트목록
        // 인덱스 입력
        Sprite[] digitSprites = Enumerable.Range(41, 10).Select(index => SheetSprite(DIGIT_PATH, index)).ToArray();
        // Badge
        Badge("LevelPrefix", row, 0f, 0f, .34f, 1f, SheetSprite(ETC_PATH, 4));
        // digits 배열
        Image[] digits = new Image[3];
        // 반복인덱스 미만 digits 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < digits.Length; i++)
        {
            // 왼쪽
            float left = .34f + .22f * i;
            // digits 항목에 Badge 설정
            digits[i] = Badge($"Digit_{i + 1}", row, left, 0f, left + .22f, 1f, digitSprites[i == 0 ? 1 : 0]);
            // digits 항목 활성화에 반복인덱스 같음 0 설정
            digits[i].enabled = i == 0;
        }

        // 배열 설정
        SetArray(view, "_digits", digits);
        // 배열 설정
        SetArray(view, "_digitSprites", digitSprites);
        // 표시객체 반환
        return view;
    }

    /// <summary>
    /// 배지
    /// </summary>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="x0">
    /// 가로 0
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="x1">
    /// 가로 1
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <returns>
    /// 배지 결과
    /// </returns>
    private static Image Badge(string name, Transform parent, float x0, float y0, float x1, float y1, Sprite sprite)
    {
        // 이미지
        Image image = Image(name, parent, x0, y0, x1, y1, Color.white, sprite);
        image.preserveAspect = true;
        return image;
    }

    /// <summary>
    /// 설정 구성
    /// </summary>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <returns>
    /// 설정 구성 결과
    /// </returns>
    private static Transform BuildSettings(Transform parent)
    {
        // 모달 트랜스폼
        Transform modal = Overlay("Settings_PopUp", parent);
        // 설정
        CharacterSettingsPopUp settings = modal.gameObject.AddComponent<CharacterSettingsPopUp>();
        // 패널
        Image panel = Image("SettingsPanel", modal, .09f, .25f, .91f, .75f, PANEL);
        // 문구
        Label("Title", panel.transform, .1f, .86f, .8f, .98f, "환경 설정", 38, INK);
        // 닫기
        Button close = Button("Close", panel.transform, .79f, .87f, .98f, .98f, "닫기");
        // Persistent 리스너 추가
        UnityEventTools.AddPersistentListener(close.onClick, settings.Close);
        // 배경음 값
        TextMeshProUGUI bgmValue = Label("BgmValue", panel.transform, .08f, .72f, .92f, .82f, "BGM", 32, INK);
        // 효과음 값
        TextMeshProUGUI sfxValue = Label("SfxValue", panel.transform, .08f, .46f, .92f, .56f, "SFX", 32, INK);
        // 배경음
        Slider bgm = BuildSlider(panel.transform, "Bgm", .60f, .70f);
        // 효과음
        Slider sfx = BuildSlider(panel.transform, "Sfx", .34f, .44f);
        // Persistent 리스너 추가
        UnityEventTools.AddPersistentListener(bgm.onValueChanged, settings.SetVolume);
        // Persistent 리스너 추가
        UnityEventTools.AddPersistentListener(sfx.onValueChanged, settings.SetVolume);
        // 피해
        TextMeshProUGUI damage = Label("DamageValue", panel.transform, .08f, .22f, .92f, .32f, "데미지 폰트", 30, INK);
        // 끄기
        Button off = Button("DamageOff", panel.transform, .08f, .11f, .47f, .21f, "OFF");
        // 시점
        Button on = Button("DamageOn", panel.transform, .53f, .11f, .92f, .21f, "ON");
        // Int Persistent 리스너 추가
        UnityEventTools.AddIntPersistentListener(off.onClick, settings.SetDamageText, 0);
        // Int Persistent 리스너 추가
        UnityEventTools.AddIntPersistentListener(on.onClick, settings.SetDamageText, 1);
        // status
        TextMeshProUGUI status = Label("Status", panel.transform, .04f, .01f, .96f, .10f, "", 25, INK);
        // 설정
        // 설정 팝업의 음량 조절 동작
        SettingsAudioControls audioControls = settings.gameObject.AddComponent<SettingsAudioControls>();
        // 피해 표시 상태와 저장 동작
        SettingsDamageDisplay damageDisplay = damage.gameObject.AddComponent<SettingsDamageDisplay>();
        // 음량 슬라이더와 수치 문구 연결
        Set(audioControls, "_bgm", bgm, "_sfx", sfx, "_bgmValue", bgmValue, "_sfxValue", sfxValue);
        // 피해 표시 문구 연결
        Set(damageDisplay, "_damageValue", damage);
        // 팝업에서 각 설정을 호출한다.
        Set(settings, "_audio", audioControls, "_damage", damageDisplay, "_status", status);
        // 게임 객체 비활성화
        modal.gameObject.SetActive(false);
        // 모달 반환
        return modal;
    }

    /// <summary>
    /// 슬라이더 구성
    /// </summary>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    /// <returns>
    /// 슬라이더 구성 결과
    /// </returns>
    private static Slider BuildSlider(Transform parent, string name, float y0, float y1)
    {
        // track
        Image track = Image(name, parent, .08f, y0, .92f, y1, DARK);
        // track raycast 대상에 참 설정
        track.raycastTarget = true;
        // slider
        Slider slider = track.gameObject.AddComponent<Slider>();
        // fill
        Image fill = Image("Fill", track.transform, 0, 0, 1, 1, new Color(.4f, .7f, .3f));
        // handle
        Image handle = Image("Handle", track.transform, 0, 0, 0, 1, PANEL);
        // handle raycast 대상에 참 설정
        handle.raycastTarget = true;
        // handle 색상에 색상 white 설정
        handle.color = Color.white;
        // 사각영역 트랜스폼 크기 프레임경과시간에 벡터 2 생성
        // 설정
        handle.rectTransform.sizeDelta = new Vector2(32, 0);
        // slider fill 사각영역에 fill 사각영역
        // 트랜스폼 설정
        slider.fillRect = fill.rectTransform;
        // slider handle 사각영역에 handle
        // 사각영역 트랜스폼 설정
        slider.handleRect = handle.rectTransform;
        // slider 대상 Graphic에 handle 설정
        slider.targetGraphic = handle;
        // slider 최소 값에 0 설정
        slider.minValue = 0;
        // slider 최대 값에 1 설정
        slider.maxValue = 1;
        // slider 방향에 방향 왼쪽 끝 오른쪽 설정
        slider.direction = Slider.Direction.LeftToRight;
        // slider 반환
        return slider;
    }

    /// <summary>
    /// 수량 치환
    /// </summary>
    /// <param name="top">
    /// 위 트랜스폼
    /// </param>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <returns>
    /// 수량 치환 결과
    /// </returns>
    private static TextMeshProUGUI ReplaceAmount(Transform top, string name)
    {
        // 원본 트랜스폼
        Transform original = FindBelow(top, name);
        // 문구
        TextMeshProUGUI text = original.GetComponent<TextMeshProUGUI>();
        // 문구 같음 빈 참조 확인
        if (text == null)
        {
            // Immediate 제거
            Object.DestroyImmediate(original.GetComponent<Image>());
            // 문구에 컴포넌트 추가 설정
            text = original.gameObject.AddComponent<TextMeshProUGUI>();
        }
        // 문구 설정
        ConfigureText(text, 34, INK);
        // 사각영역
        RectTransform rect = (RectTransform)original;
        // 경계 설정
        SetBounds(rect, .38f, .15f, .96f, .85f);
        // 문구 문구에 문자열 설정
        text.text = "0";
        // 문구 반환
        return text;
    }

    /// <summary>
    /// 오버레이
    /// </summary>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <returns>
    /// 오버레이 결과
    /// </returns>
    private static Transform Overlay(string name, Transform parent)
    {
        // 오버레이
        Image overlay = Image(name, parent, 0, 0, 1, 1, new Color(0, 0, 0, .65f));
        overlay.raycastTarget = true;
        return overlay.transform;
    }

    /// <summary>
    /// 사각영역
    /// </summary>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="x0">
    /// 가로 0
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="x1">
    /// 가로 1
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    /// <returns>
    /// 사각영역 결과
    /// </returns>
    private static Transform Rect(string name, Transform parent, float x0, float y0, float x1, float y1)
    {
        // obj
        GameObject obj = new(name, typeof(RectTransform));
        // obj 레이어에 5 설정
        obj.layer = 5;
        // 사각영역
        RectTransform rect = (RectTransform)obj.transform;
        // 부모 설정
        rect.SetParent(parent, false);
        // 경계 설정
        SetBounds(rect, x0, y0, x1, y1);
        // 사각영역 반환
        return rect;
    }

    /// <summary>
    /// 경계 설정
    /// </summary>
    /// <param name="rect">
    /// 사각영역
    /// </param>
    /// <param name="x0">
    /// 가로 0
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="x1">
    /// 가로 1
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    private static void SetBounds(RectTransform rect, float x0, float y0, float x1, float y1)
    {
        // 부모 크기
        Vector2 parentSize = ((RectTransform)rect.parent).rect.size;
        // 최소 벡터
        Vector2 min = new(x0, y0);
        // 최대 벡터
        Vector2 max = new(x1, y1);
        // 중심 벡터
        Vector2 center = (min + max) * 0.5f;
        // 앵커 벡터
        Vector2 anchor = new(Mathf.Round(center.x * 2f) * 0.5f, Mathf.Round(center.y * 2f) * 0.5f);
        // span 벡터
        Vector2 span = new(x1 - x0 >= .75f ? 1f : 0f, y1 - y0 >= .75f ? 1f : 0f);
        // 사각영역 앵커 최소에 벡터 2 생성 설정
        rect.anchorMin = new Vector2(span.x > 0f ? 0f : anchor.x, span.y > 0f ? 0f : anchor.y);
        // 사각영역 앵커 최대에 사각영역 앵커 최소 더하기
        // span 설정
        rect.anchorMax = rect.anchorMin + span;
        // 사각영역 anchored 위치에 비율 벡터 2 설정
        rect.anchoredPosition = Vector2.Scale(center - rect.anchorMin - span * 0.5f, parentSize);
        // 사각영역 크기 프레임경과시간에 비율 벡터 2 설정
        rect.sizeDelta = Vector2.Scale(max - min - span, parentSize);
    }

    /// <summary>
    /// 이미지
    /// </summary>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="x0">
    /// 가로 0
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="x1">
    /// 가로 1
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <param name="sprite">
    /// 스프라이트
    /// </param>
    /// <returns>
    /// 이미지 결과
    /// </returns>
    private static Image Image(string name, Transform parent, float x0, float y0, float x1, float y1, Color color, Sprite sprite = null)
    {
        // 이미지
        Image image = Rect(name, parent, x0, y0, x1, y1).gameObject.AddComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    /// <summary>
    /// 문구
    /// </summary>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="x0">
    /// 가로 0
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="x1">
    /// 가로 1
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    /// <param name="value">
    /// 값
    /// </param>
    /// <param name="size">
    /// 크기
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    /// <returns>
    /// 문구 결과
    /// </returns>
    private static TextMeshProUGUI Label(string name, Transform parent, float x0, float y0, float x1, float y1, string value, int size, Color color)
    {
        // 문구
        TextMeshProUGUI text = Rect(name, parent, x0, y0, x1, y1).gameObject.AddComponent<TextMeshProUGUI>();
        ConfigureText(text, size, color);
        text.text = value;
        return text;
    }

    /// <summary>
    /// 문구 설정
    /// </summary>
    /// <param name="text">
    /// 문구
    /// </param>
    /// <param name="size">
    /// 크기
    /// </param>
    /// <param name="color">
    /// 색상
    /// </param>
    private static void ConfigureText(TextMeshProUGUI text, int size, Color color)
    {
        // 문구 글꼴에 텍스트 설정 기본 글꼴 에셋 설정
        text.font = TMP_Settings.defaultFontAsset;
        // 문구 글꼴 크기에 크기 설정
        text.fontSize = size;
        // 문구 색상에 색상 설정
        text.color = color;
        // 문구 정렬방식에 문구 정렬방식 Options 중심 설정
        text.alignment = TextAlignmentOptions.Center;
        // 문구 raycast 대상에 거짓 설정
        text.raycastTarget = false;
        // 문구 문구 Wrapping 모드에 문구 Wrapping
        // Modes 일반 설정
        text.textWrappingMode = TextWrappingModes.Normal;
        // 문구 overflow 모드에 문구 Overflow
        // Modes Truncate 설정
        text.overflowMode = TextOverflowModes.Truncate;
    }

    /// <summary>
    /// 버튼
    /// </summary>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="parent">
    /// 부모 트랜스폼
    /// </param>
    /// <param name="x0">
    /// 가로 0
    /// </param>
    /// <param name="y0">
    /// 세로 0
    /// </param>
    /// <param name="x1">
    /// 가로 1
    /// </param>
    /// <param name="y1">
    /// 세로 1
    /// </param>
    /// <param name="text">
    /// 문구
    /// </param>
    /// <returns>
    /// 버튼 결과
    /// </returns>
    private static Button Button(string name, Transform parent, float x0, float y0, float x1, float y1, string text)
    {
        // 이미지
        Image image = Image(name, parent, x0, y0, x1, y1, DARK);
        // 이미지 raycast 대상에 참 설정
        image.raycastTarget = true;
        // 버튼
        Button button = image.gameObject.AddComponent<Button>();
        // 버튼 대상 Graphic에 이미지 설정
        button.targetGraphic = image;
        // 문구
        Label("Label", image.transform, .02f, .02f, .98f, .98f, text, 28, Color.white);
        // 버튼 반환
        return button;
    }

    /// <summary>
    /// 스프라이트
    /// </summary>
    /// <param name="path">
    /// 경로
    /// </param>
    /// <returns>
    /// 스프라이트 결과
    /// </returns>
    private static Sprite Sprite(string path)
    {
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().First();
    }

    /// <summary>
    /// 아이콘
    /// </summary>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <returns>
    /// 아이콘 결과
    /// </returns>
    private static Sprite Icon(int index)
    {
        return SheetSprite(ICON_PATH, index);
    }

    /// <summary>
    /// 시트 스프라이트
    /// </summary>
    /// <param name="path">
    /// 경로
    /// </param>
    /// <param name="index">
    /// 인덱스
    /// </param>
    /// <returns>
    /// 시트 스프라이트 결과
    /// </returns>
    private static Sprite SheetSprite(string path, int index)
    {
        // 이름
        string name = System.IO.Path.GetFileNameWithoutExtension(path);
        // 값 입력
        return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().Single(value => value.name == $"{name}_{index}");
    }

    /// <summary>
    /// 캐릭터 화면 설정 찾기
    /// </summary>
    /// <param name="scene">
    /// 씬
    /// </param>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <returns>
    /// 캐릭터 화면 설정 찾기 결과
    /// </returns>
    private static Transform Find(Scene scene, string name)
    {
        // 값 입력
        // 값 입력
        return scene.GetRootGameObjects().SelectMany(value => value.GetComponentsInChildren<Transform>(true)).First(value => value.name == name);
    }

    /// <summary>
    /// Below 찾기
    /// </summary>
    /// <param name="root">
    /// 루트 트랜스폼
    /// </param>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <returns>
    /// Below
    /// </returns>
    private static Transform FindBelow(Transform root, string name)
    {
        // 값 입력
        return root.GetComponentsInChildren<Transform>(true).First(value => value.name == name);
    }

    /// <summary>
    /// 캐릭터 화면 설정 설정
    /// </summary>
    /// <param name="target">
    /// 대상
    /// </param>
    /// <param name="fields">
    /// fields 배열
    /// </param>
    private static void Set(Object target, params object[] fields)
    {
        // 데이터
        SerializedObject data = new(target);
        // 반복인덱스
        for (int i = 0; i < fields.Length; i += 2)
        {
            data.FindProperty((string)fields[i]).objectReferenceValue = (Object)fields[i + 1];
        }
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// 배열 설정
    /// </summary>
    /// <param name="target">
    /// 대상
    /// </param>
    /// <param name="name">
    /// 이름
    /// </param>
    /// <param name="values">
    /// 값목록
    /// </param>
    private static void SetArray<T>(Object target, string name, T[] values) where T : Object
    {
        // 데이터
        SerializedObject data = new(target);
        // 배열
        SerializedProperty array = data.FindProperty(name);
        // 배열 배열 크기에 값목록 길이 설정
        array.arraySize = values.Length;
        // 반복인덱스 미만 값목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < values.Length; i++)
        {
            // 객체 Reference 값에 값목록 항목 설정
            array.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
        }
        // Modified Properties Without
        // Undo 적용
        data.ApplyModifiedPropertiesWithoutUndo();
    }

    /// <summary>
    /// Presentations 설정
    /// </summary>
    /// <param name="target">
    /// 대상
    /// </param>
    /// <param name="values">
    /// 값목록
    /// </param>
    private static void SetPresentations(CharacterWindow target, CharacterPresentation[] values)
    {
        // 데이터
        SerializedObject data = new(target);
        // 배열
        SerializedProperty array = data.FindProperty("_characters");
        // 배열 배열 크기에 값목록 길이 설정
        array.arraySize = values.Length;
        // 반복인덱스 미만 값목록 길이 동안 반복
        // 반복인덱스
        for (int i = 0; i < values.Length; i++)
        {
            // 배열 속성 At 인덱스 조회 결과
            SerializedProperty item = array.GetArrayElementAtIndex(i);
            // int 값에 값목록 항목 캐릭터 ID 설정
            item.FindPropertyRelative("CharacterId").intValue = values[i].CharacterId;
            // 객체 Reference 값에 값목록 항목 초상화 설정
            item.FindPropertyRelative("Portrait").objectReferenceValue = values[i].Portrait;
            // 객체 Reference 값에 값목록 항목 컨트롤러 설정
            item.FindPropertyRelative("Controller").objectReferenceValue = values[i].Controller;
            // 이름목록
            SerializedProperty names = item.FindPropertyRelative("SkillNames");
            // 이름목록 배열 크기에 4 설정
            names.arraySize = 4;
            // 내부인덱스 미만 4 동안 반복
            // 내부인덱스
            for (int j = 0; j < 4; j++)
            {
                // 문자열 값에 값목록 항목 스킬 이름목록 항목 설정
                names.GetArrayElementAtIndex(j).stringValue = values[i].SkillNames[j];
            }
            // icons
            SerializedProperty icons = item.FindPropertyRelative("SkillIcons");
            // icons 배열 크기에 4 설정
            icons.arraySize = 4;
            // 내부인덱스 미만 4 동안 반복
            // 내부인덱스
            for (int j = 0; j < 4; j++)
            {
                // 객체 Reference 값에 값목록 항목 스킬
                // Icons 항목 설정
                icons.GetArrayElementAtIndex(j).objectReferenceValue = values[i].SkillIcons[j];
            }
        }
        // Modified Properties Without
        // Undo 적용
        data.ApplyModifiedPropertiesWithoutUndo();
    }

}
#endif

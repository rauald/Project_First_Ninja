using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
internal static class UIImageInspector
{
    // PAGE 크기
    private const int PAGE_SIZE = 24;
    // 루트
    private static GameObject _root;
    // 열기 여부
    private static bool _isOpen;
    // search
    private static string _search = string.Empty;
    // page
    private static int _page;
    // expanded Clips
    private static readonly HashSet<AnimationClip> _expandedClips = new();

    // 화면 이미지 Inspector 초기화
    static UIImageInspector()
    {
        Editor.finishedDefaultHeaderGUI += DrawImages;
    }

    /// <summary>
    /// 이미지목록 추첨
    /// </summary>
    /// <param name="editor">
    /// 에디터
    /// </param>
    private static void DrawImages(Editor editor)
    {
        // targets 길이 다름 1 확인
        if (editor.targets.Length != 1)
        {
            // 함수 실행 종료
            return;
        }

        // 에디터 대상 패턴 일치 여부 확인
        // 클립 추출 값
        if (editor.target is AnimationClip clip)
        {
            // 클립 Frames 추첨
            DrawClipFrames(clip, AnimationUtility.GetObjectReferenceCurveBindings(clip)
                // Where 처리
                .Where(IsImageBinding).ToArray());
            // 함수 실행 종료
            return;
        }

        // 에디터 대상 패턴 일치 여부 확인
        // 루트 추출 값
        if (editor.target is not GameObject root)
        {
            // 함수 실행 종료
            return;
        }

        // 이미지 Components
        var imageComponents = root.GetComponentsInChildren<Component>(true)
            // Where 처리
            // 컴포넌트 입력
            .Where(component => component is Image or RawImage or SpriteRenderer)
            // 끝 배열 처리
            .ToArray();
        // 이미지 Components 길이 같음 0 확인
        if (imageComponents.Length == 0)
        {
            // 함수 실행 종료
            return;
        }

        // 루트 다름 루트 확인
        if (_root != root)
        {
            // 루트에 루트 설정
            _root = root;
            // search에 빈값 설정
            _search = string.Empty;
            // page에 0 설정
            _page = 0;
        }

        // 여부 열기에 Foldout 에디터 GUI 배치 설정
        _isOpen = EditorGUILayout.Foldout(_isOpen, "이미지 교체", true);
        // 반대 여부 열기 확인
        if (!_isOpen)
        {
            // 함수 실행 종료
            return;
        }

        // search
        string search = EditorGUILayout.TextField("오브젝트 경로 검색", _search);
        // search 다름 search 확인
        if (search != _search)
        {
            // search에 search 설정
            _search = search;
            // page에 0 설정
            _page = 0;
        }

        // images
        var images = imageComponents
            // Select 처리
            // 컴포넌트 입력
            .Select(component => (Component: component, Path: GetPath(root, component)))
            // Where 처리
            // 항목 입력
            .Where(entry => entry.Path.IndexOf(_search, System.StringComparison.OrdinalIgnoreCase) >= 0)
            // 끝 배열 처리
            .ToArray();

        // images 길이 같음 0 확인
        if (images.Length == 0)
        {
            // Help Box
            EditorGUILayout.HelpBox("검색 조건에 맞는 이미지가 없습니다.", MessageType.Info);
            // 함수 실행 종료
            return;
        }

        // 마지막 Page
        int lastPage = (images.Length - 1) / PAGE_SIZE;
        // page에 제한 설정
        _page = Mathf.Clamp(_page, 0, lastPage);
        // 마지막 Page 초과 0 확인
        if (lastPage > 0)
        {
            // 블록 종료 때 자원 해제
            using (new EditorGUILayout.HorizontalScope())
            {
                // 블록 종료 때 자원 해제
                using (new EditorGUI.DisabledScope(_page == 0))
                {
                    // 버튼 GUI 배치 확인
                    if (GUILayout.Button("이전"))
                        // page 감소
                        _page--;
                }

                // 문구 GUI 배치
                GUILayout.Label($"{_page + 1} / {lastPage + 1} 페이지 · {images.Length}개");

                // 블록 종료 때 자원 해제
                using (new EditorGUI.DisabledScope(_page == lastPage))
                {
                    // 버튼 GUI 배치 확인
                    if (GUILayout.Button("다음"))
                        // page 증가
                        _page++;
                }
            }
        }

        // 항목 순회 항목
        foreach (var entry in images.Skip(_page * PAGE_SIZE).Take(PAGE_SIZE))
        {
            // 컴포넌트
            Component component = entry.Component;
            // 블록 종료 때 자원 해제
            using (new EditorGUILayout.HorizontalScope())
            {
                // 문구 열
                EditorGUILayout.LabelField(new GUIContent(entry.Path, entry.Path), EditorStyles.boldLabel);
                // 컴포넌트 게임 객체 다름 루트 그리고 버튼 GUI 배치
                // 확인
                if (component.gameObject != root && GUILayout.Button("선택", GUILayout.Width(44)))
                {
                    // 선택 액티브 게임 객체에 컴포넌트 게임 객체 설정
                    Selection.activeGameObject = component.gameObject;
                }
            }

            // serialized 인스턴스
            using var serialized = new SerializedObject(component);
            // 스프라이트 여부
            bool isSprite = component is not RawImage;
            // Property 열
            EditorGUILayout.PropertyField(serialized.FindProperty(isSprite ? "m_Sprite" : "m_Texture"),
                // GUI 콘텐츠 생성 인수 전달
                new GUIContent(isSprite ? "스프라이트" : "텍스처"));
            // Modified Properties 적용
            serialized.ApplyModifiedProperties();

            // 컴포넌트 게임 객체 같음 루트 확인
            if (component.gameObject == root)
            {
                // Animated 스프라이트 Sources 추첨
                DrawAnimatedSpriteSources(component);
            }
        }
    }

    /// <summary>
    /// 경로 조회
    /// </summary>
    /// <param name="root">
    /// 루트
    /// </param>
    /// <param name="component">
    /// 컴포넌트
    /// </param>
    /// <returns>
    /// 경로
    /// </returns>
    private static string GetPath(GameObject root, Component component)
    {
        if (component.gameObject == root)
        {
            return root.name;
        }

        return root.name + "/" + AnimationUtility.CalculateTransformPath(component.transform, root.transform);
    }

    /// <summary>
    /// Animated 스프라이트 Sources 추첨
    /// </summary>
    /// <param name="component">
    /// 컴포넌트
    /// </param>
    private static void DrawAnimatedSpriteSources(Component component)
    {
        // 애니메이터 순회 항목
        foreach (Animator animator in component.GetComponentsInParent<Animator>(true))
        {
            // 애니메이터 runtime 애니메이터 컨트롤러 같음 빈
            // 참조 확인
            if (animator.runtimeAnimatorController == null)
            {
                // 다음 반복 항목으로 이동
                continue;
            }

            // 경로
            string path = AnimationUtility.CalculateTransformPath(component.transform, animator.transform);
            // 클립 순회 항목
            foreach (AnimationClip clip in animator.runtimeAnimatorController.animationClips.Distinct())
            {
                // 클립 같음 빈 참조 확인
                if (clip == null)
                {
                    // 다음 반복 항목으로 이동
                    continue;
                }

                // 클립 Frames 추첨
                DrawClipFrames(clip, AnimationUtility.GetObjectReferenceCurveBindings(clip)
                    // Where 처리
                    // binding 입력
                    .Where(binding => binding.path == path && binding.type == component.GetType()
                        // 여부 이미지 Binding도 검사
                        && IsImageBinding(binding)).ToArray());
            }
        }
    }

    /// <summary>
    /// 이미지 바인딩 여부
    /// </summary>
    /// <param name="binding">
    /// 바인딩
    /// </param>
    /// <returns>
    /// 이미지 바인딩 여부
    /// </returns>
    private static bool IsImageBinding(EditorCurveBinding binding)
    {
        return ((binding.type == typeof(Image) || binding.type == typeof(SpriteRenderer))
                && binding.propertyName == "m_Sprite")
            || (binding.type == typeof(RawImage) && binding.propertyName == "m_Texture");
    }

    /// <summary>
    /// 클립 프레임목록 추첨
    /// </summary>
    /// <param name="clip">
    /// 클립
    /// </param>
    /// <param name="bindings">
    /// bindings 배열
    /// </param>
    private static void DrawClipFrames(AnimationClip clip, EditorCurveBinding[] bindings)
    {
        // bindings 길이 같음 0 확인
        if (bindings.Length == 0)
        {
            // 함수 실행 종료
            return;
        }

        // was Expanded 여부
        bool wasExpanded = _expandedClips.Contains(clip);
        // Expanded 여부
        bool isExpanded = EditorGUILayout.Foldout(wasExpanded, $"애니메이션 이미지 프레임 · {clip.name}", true);
        // 반대 여부 Expanded 확인
        if (!isExpanded)
        {
            // expanded Clips 클립 제거
            _expandedClips.Remove(clip);
            // 함수 실행 종료
            return;
        }

        // expanded Clips 클립 추가
        _expandedClips.Add(clip);
        // 버튼 GUI 배치 확인
        if (GUILayout.Button($"프로젝트에서 {clip.name} 찾기"))
        {
            // Ping 객체
            EditorGUIUtility.PingObject(clip);
        }

        // Editable 여부
        bool isEditable = AssetDatabase.IsMainAsset(clip) && AssetDatabase.IsOpenForEdit(clip);
        // 반대 여부 Editable 확인
        if (!isEditable)
        {
            // Help Box
            EditorGUILayout.HelpBox("가져온 클립 또는 읽기 전용 클립입니다. 편집 가능한 Animation Clip에서 프레임을 변경할 수 있습니다.", MessageType.Info);
        }

        // 블록 종료 때 자원 해제
        using (new EditorGUI.DisabledScope(!isEditable))
        {
            // binding 순회 항목
            foreach (EditorCurveBinding binding in bindings)
            {
                // Binding Frames 추첨
                DrawBindingFrames(clip, binding);
            }
        }
    }

    /// <summary>
    /// 바인딩 프레임목록 추첨
    /// </summary>
    /// <param name="clip">
    /// 클립
    /// </param>
    /// <param name="binding">
    /// 바인딩
    /// </param>
    private static void DrawBindingFrames(AnimationClip clip, EditorCurveBinding binding)
    {
        // frames
        var frames = AnimationUtility.GetObjectReferenceCurve(clip, binding);
        // frames 길이 같음 0 확인
        if (frames.Length == 0)
        {
            // 함수 실행 종료
            return;
        }

        // 문구 열
        EditorGUILayout.LabelField(string.IsNullOrEmpty(binding.path) ? "애니메이터 오브젝트" : binding.path,
            // 에디터 Styles bold 문구 인수 전달
            EditorStyles.boldLabel);
        // 에셋 유형
        var assetType = binding.type == typeof(RawImage) ? typeof(Texture) : typeof(Sprite);

        // Change Check 시작
        EditorGUI.BeginChangeCheck();
        // 인덱스 미만 frames 길이 동안 반복
        // 인덱스
        for (int index = 0; index < frames.Length; index++)
        {
            // frames 항목 값에 객체 열 설정
            frames[index].value = EditorGUILayout.ObjectField($"{index + 1} · {frames[index].time:0.###}초",
                // frames 항목 값 인수 전달
                frames[index].value, assetType, false);
        }

        // Change Check 종료 확인
        if (EditorGUI.EndChangeCheck())
        {
            // 객체 기록
            Undo.RecordObject(clip, "UI 애니메이션 이미지 교체");
            // 객체 Reference 곡선 설정
            AnimationUtility.SetObjectReferenceCurve(clip, binding, frames);
            // Dirty 설정
            EditorUtility.SetDirty(clip);
        }
    }
}

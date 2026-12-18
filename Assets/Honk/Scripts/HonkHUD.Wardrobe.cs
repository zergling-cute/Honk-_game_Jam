using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Honk
{
    /// <summary>
    /// 옷장(스킨 고르기) 창. 메인 화면의 옷 버튼으로 연다.
    /// 위: 농부 / 거위 고르기. 가운데: 고른 캐릭터가 제자리에서 달리는 3D 모습 (좌우로 끌면 돌아감).
    /// 양옆 화살표: 스킨 넘기기 (넘기는 즉시 그 스킨으로 바뀌고 저장된다).
    /// </summary>
    public partial class HonkHUD
    {
        GameObject wardrobePanel;
        bool wardrobeOpen;
        int wardrobeKind; // 0 = 농부, 1 = 거위, 2 = 맵
        readonly Image[] wardrobeTabs = new Image[3];
        readonly RectTransform[] wardrobeTabRects = new RectTransform[3];
        Text wardrobeIndexText;
        RawImage wardrobeView;
        HonkDragRotate wardrobeDrag;
        float wardrobePunch;

        // 3D 미리보기 (게임 장면에서 멀리 떨어진 곳에 세워 두고 따로 찍는다)
        Transform previewPivot;
        Camera previewCamera;
        RenderTexture previewTexture;
        GameObject previewModel;

        void BuildWardrobe(RectTransform parent)
        {
            var panel = NewRect("Wardrobe", parent);
            Stretch(panel);
            AddImage(panel, new Color(0f, 0f, 0f, 0.6f), null, false); // 뒤쪽 터치 막기
            wardrobePanel = panel.gameObject;

            var box = NewRect("Box", panel);
            Place(box, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 30f), new Vector2(920f, 1360f));
            if (art && art.panelFrame)
                AddImage(box, Color.white, art.panelFrame, art.panelFrame.border != Vector4.zero).pixelsPerUnitMultiplier = PanelBorderScale;
            else
                AddImage(box, new Color32(250, 236, 205, 250), roundSprite, true);

            BuildCloseButton(box, CloseWardrobe);

            // 위: 농부 / 거위
            // 위: 농부 / 거위 / 맵
            WardrobeTab(box, 0, -210f, IconId.Farmer);
            WardrobeTab(box, 1, 0f, IconId.Goose);
            WardrobeTab(box, 2, 210f, IconId.Hay);

            // 가운데: 달리는 캐릭터
            var view = NewRect("Preview", box);
            Place(view, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(560f, 720f));
            AddImage(view, new Color32(255, 243, 214, 255), roundSprite, true).raycastTarget = false;
            var model = NewRect("Model", view);
            Stretch(model);
            model.offsetMin = new Vector2(14f, 14f);
            model.offsetMax = new Vector2(-14f, -14f);
            wardrobeView = model.gameObject.AddComponent<RawImage>();
            wardrobeDrag = model.gameObject.AddComponent<HonkDragRotate>();

            // 양옆 화살표
            WardrobeArrow(box, -1);
            WardrobeArrow(box, 1);

            // 아래: 몇 번째 스킨인지 (1/2)
            wardrobeIndexText = NewText(box, "Index", "1/1", 64, new Color32(92, 44, 18, 255), TextAnchor.MiddleCenter);
            wardrobeIndexText.GetComponent<Outline>().enabled = false;
            Place(wardrobeIndexText.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0.5f), new Vector2(0f, 130f), new Vector2(400f, 100f));

            wardrobePanel.SetActive(false);
        }

        void WardrobeTab(RectTransform box, int index, float x, IconId icon)
        {
            var tab = NewRect("Tab" + index, box);
            Place(tab, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(x, -170f), new Vector2(190f, 190f));
            wardrobeTabs[index] = AddImage(tab, Dark, circleSprite, false);
            wardrobeTabRects[index] = tab;
            var button = tab.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.targetGraphic = wardrobeTabs[index];
            button.onClick.AddListener(() => SelectWardrobeTab(index));
            var pic = NewRect("Icon", tab);
            Place(pic, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(150f, 150f));
            AddIcon(pic, icon);
        }

        void WardrobeArrow(RectTransform box, int direction)
        {
            UnityAction step = () => StepSkin(direction);
            RectTransform arrow;
            if (art && art.arrowButton)
            {
                arrow = NewRect("Arrow" + direction, box);
                Place(arrow, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(direction * 365f, -70f), new Vector2(140f, 140f));
                var image = AddImage(arrow, Color.white, art.arrowButton, false);
                var button = arrow.gameObject.AddComponent<Button>();
                button.targetGraphic = image;
                button.onClick.AddListener(step);
                arrow.gameObject.AddComponent<HonkPressScale>();
            }
            else
            {
                arrow = RoundButton(box, new Vector2(0.5f, 0.5f), new Vector2(direction * 365f, -70f), 140f, IconId.Resume, Orange, step);
            }
            // 그림은 오른쪽을 가리킨다. 왼쪽 것은 반 바퀴 돌린다
            if (direction < 0) arrow.localRotation = Quaternion.Euler(0f, 0f, 180f);
        }

        // ---------------------------------------------------------------- 열기 / 닫기

        void OpenWardrobe()
        {
            if (introRunning || loadingActive || menuSettingsOpen || comicStep > 0 || !game || game.State != GameState.Ready) return;
            wardrobeOpen = true;
            wardrobePanel.SetActive(true);
            EnsurePreviewStage();
            previewCamera.enabled = true;
            previewPivot.localRotation = Quaternion.Euler(0f, 25f, 0f);
            RefreshWardrobe(true);
        }

        void CloseWardrobe()
        {
            wardrobeOpen = false;
            if (wardrobePanel) wardrobePanel.SetActive(false);
            if (previewCamera) previewCamera.enabled = false;
            if (previewModel) Destroy(previewModel);
            previewModel = null;
        }

        void SelectWardrobeTab(int kind)
        {
            if (wardrobeKind == kind) return;
            wardrobeKind = kind;
            previewPivot.localRotation = Quaternion.Euler(0f, 25f, 0f);
            RefreshWardrobe(true);
        }

        /// <summary>다음 / 이전 스킨으로. 끝에서 넘기면 처음으로 돌아온다.</summary>
        void StepSkin(int direction)
        {
            int count = WardrobeCount();
            if (count <= 1)
            {
                wardrobePunch = 1f;
                return;
            }
            int index = (WardrobeSelected() + direction + count) % count;
            if (wardrobeKind == 2)
            {
                HonkSkins.SelectMap(index);
                if (game) game.ApplyMapSkin();
            }
            else
            {
                HonkSkins.Select(wardrobeKind == 1, index);
                if (game) game.ApplySkins();
            }
            wardrobePunch = 1f;
            RefreshWardrobe(wardrobeKind == 2); // 맵은 프랍을 새 그림으로 다시 세운다
        }

        void RefreshWardrobe(bool rebuildModel)
        {
            for (int i = 0; i < wardrobeTabs.Length; i++)
            {
                bool on = i == wardrobeKind;
                wardrobeTabs[i].color = on ? Orange : Dark;
                wardrobeTabRects[i].localScale = Vector3.one * (on ? 1.1f : 0.9f);
            }
            int count = Mathf.Max(1, WardrobeCount());
            wardrobeIndexText.text = (WardrobeSelected() + 1) + "/" + count;

            // 맵은 돌려 보지 않는다. 배경색도 하늘색으로
            wardrobeDrag.enabled = wardrobeKind != 2;
            if (previewCamera) previewCamera.backgroundColor = wardrobeKind == 2 ? new Color32(150, 208, 246, 255) : new Color32(255, 243, 214, 255);
            if (rebuildModel || !previewModel) BuildPreviewModel();
            if (previewModel && wardrobeKind != 2) HonkSkins.Apply(previewModel.transform, HonkSkins.Current(art, wardrobeKind == 1));
        }

        int WardrobeCount() => wardrobeKind == 2 ? HonkSkins.MapCount(art) : HonkSkins.Count(art, wardrobeKind == 1);
        int WardrobeSelected() => wardrobeKind == 2 ? HonkSkins.MapSelected(art) : HonkSkins.Selected(art, wardrobeKind == 1);

        void UpdateWardrobe()
        {
            if (!wardrobeOpen) return;
            wardrobePunch = Mathf.MoveTowards(wardrobePunch, 0f, Time.unscaledDeltaTime * 5f);
            if (wardrobeView) wardrobeView.rectTransform.localScale = Vector3.one * (1f + wardrobePunch * 0.06f);
            ScrollMapPreview();
        }

        // ---------------------------------------------------------------- 3D 미리보기

        void EnsurePreviewStage()
        {
            if (previewPivot) return;
            var stage = new GameObject("WardrobePreview").transform;
            stage.position = new Vector3(0f, -500f, 0f); // 게임 카메라에 안 잡히는 먼 곳
            previewPivot = new GameObject("Pivot").transform;
            previewPivot.SetParent(stage, false);

            var camObject = new GameObject("PreviewCamera");
            camObject.transform.SetParent(stage, false);
            camObject.transform.localPosition = new Vector3(0f, 1.3f, 6.2f); // 캐릭터 앞쪽에서 얼굴을 본다
            camObject.transform.LookAt(stage.position + Vector3.up * 1.15f);
            previewCamera = camObject.AddComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color32(255, 243, 214, 255);
            previewCamera.fieldOfView = 28f;
            previewCamera.nearClipPlane = 0.1f;
            previewCamera.farClipPlane = 30f;
            previewTexture = new RenderTexture(532, 692, 16) { name = "WardrobePreview" };
            previewCamera.targetTexture = previewTexture;
            previewCamera.enabled = false;
            wardrobeView.texture = previewTexture;
            wardrobeDrag.target = previewPivot;
        }

        void BuildPreviewModel()
        {
            if (previewModel) Destroy(previewModel);
            previewModel = null;
            mapPreviewChunks.Clear();
            if (!art || !game) return;
            if (wardrobeKind == 2)
            {
                BuildMapPreview();
                return;
            }
            bool wardrobeGoose = wardrobeKind == 1;
            var slot = wardrobeGoose ? art.goose : art.farmer;
            if (slot != null && slot.HasModel)
            {
                previewModel = Instantiate(slot.prefab, previewPivot);
                var t = previewModel.transform;
                t.localPosition = slot.positionOffset;
                t.localRotation = Quaternion.Euler(slot.rotationOffset);
                t.localScale = slot.prefab.transform.localScale * slot.scale;
            }
            else
            {
                // 넣은 모델이 없으면 게임 안의 기본 도형 모습을 그대로 복사해 보여 준다
                var source = wardrobeGoose ? (game.goose ? game.goose.transform : null) : (game.farmer ? game.farmer.transform : null);
                var visual = HonkArt.FindVisual(source);
                if (!visual) return;
                previewModel = Instantiate(visual.gameObject, previewPivot);
                previewModel.transform.localPosition = Vector3.zero;
                previewModel.transform.localRotation = Quaternion.identity;
            }
            foreach (var c in previewModel.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            previewModel.SetActive(true);
        }

        // 맵 미리보기: 작게 줄인 길이 게임에서처럼 앞으로 흘러간다
        const int MapPreviewChunks = 7;
        const float MapPreviewScale = 0.1f;
        readonly System.Collections.Generic.List<Transform> mapPreviewChunks = new System.Collections.Generic.List<Transform>();
        float mapPreviewLength = 20f;

        /// <summary>
        /// 맵 스킨 미리보기: 실제 길 조각(길, 잔디, 울타리, 길가 프랍)을 작게 줄여 여러 개 이어 놓고,
        /// 달릴 때처럼 카메라 쪽으로 흘려보낸다. 돌려 보기는 없다.
        /// </summary>
        void BuildMapPreview()
        {
            mapPreviewChunks.Clear();
            previewPivot.localRotation = Quaternion.identity;
            var stage = new GameObject("MapPreview");
            previewModel = stage;
            stage.transform.SetParent(previewPivot, false);
            // 게임의 앞쪽(+Z)이 미리보기 카메라에서 멀어지는 쪽이 되게 반 바퀴 돌리고, 게임 카메라처럼 내려다보이게 먼 쪽을 들어 올린다
            stage.transform.localPosition = new Vector3(0f, 0.25f, 2.2f);
            stage.transform.localRotation = Quaternion.Euler(-22f, 180f, 0f);
            stage.transform.localScale = Vector3.one * MapPreviewScale;
            if (!game || !game.track) return;
            mapPreviewLength = game.track.ChunkLength;
            for (int i = 0; i < MapPreviewChunks; i++)
            {
                var chunk = game.track.MakePreviewChunk(stage.transform);
                if (!chunk) break;
                chunk.transform.localPosition = new Vector3(0f, 0f, (i - 1) * mapPreviewLength);
                mapPreviewChunks.Add(chunk.transform);
            }
        }

        void ScrollMapPreview()
        {
            if (wardrobeKind != 2 || mapPreviewChunks.Count == 0 || !previewModel) return;
            float speed = config ? config.farmerSpeed : 12f;
            float step = speed * Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float total = mapPreviewLength * mapPreviewChunks.Count;
            for (int i = 0; i < mapPreviewChunks.Count; i++)
            {
                var chunk = mapPreviewChunks[i];
                if (!chunk) continue;
                var p = chunk.localPosition;
                p.z -= step;                                   // 카메라 쪽으로 다가온다
                if (p.z < -1.5f * mapPreviewLength) p.z += total; // 지나간 조각은 맨 뒤로
                chunk.localPosition = p;
            }
        }

        void ReleaseWardrobe()
        {
            if (previewTexture) previewTexture.Release();
        }
    }
}

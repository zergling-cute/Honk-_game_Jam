using UnityEngine;
using UnityEngine.UI;

namespace Honk
{
    // 시작 만화, 결과 그림, 옷장(스킨). 팀원 브랜치의 구성을 이 화면에 맞춰 옮겼다.
    public partial class HonkHUD
    {
        static RawImage Art(string name, RectTransform parent, string path)
        {
            var image = NewRect(name, parent).gameObject.AddComponent<RawImage>();
            image.texture = Resources.Load<Texture2D>(path);
            image.raycastTarget = false;
            return image;
        }

        Button ArtButton(string name, RectTransform parent, string path, UnityEngine.Events.UnityAction click)
        {
            var image = Art(name, parent, path);
            image.raycastTarget = true;
            var button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(click);
            return button;
        }

        // 화면을 덮는 막은 가장자리 밖까지 그려 맨 윗줄에 뒤 화면이 비치지 않게 한다.
        static void Bleed(RectTransform rect)
        {
            Stretch(rect);
            rect.offsetMin = Vector2.one * -8f;
            rect.offsetMax = Vector2.one * 8f;
        }

        // ---------------------------------------------------------------- 시작 만화

        GameObject comic;
        readonly RectTransform[] comicCuts = new RectTransform[3];
        readonly float[] comicShownAt = new float[3];
        static readonly float[] ComicTilt = { -1.6f, 1.4f, -0.8f };
        int comicStep;

        void BuildComic(RectTransform parent)
        {
            var panel = NewRect("Comic", parent);
            Bleed(panel);
            comic = panel.gameObject;
            var back = AddImage(panel, new Color(0.09f, 0.06f, 0.04f, 0.94f), null, false);
            var next = comic.AddComponent<Button>();
            next.transition = Selectable.Transition.None;
            next.targetGraphic = back;
            next.navigation = new Navigation { mode = Navigation.Mode.None };
            next.onClick.AddListener(AdvanceComic);

            // 세 컷을 세로로 쌓는다. (1080x1920 기준, 컷 비율 2:1)
            for (int i = 0; i < comicCuts.Length; i++)
            {
                var cut = comicCuts[i] = NewRect("Cut" + (i + 1), panel);
                Place(cut, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0f, (1 - i) * 526f), new Vector2(1000f, 500f));
                AddImage(cut, Cream, roundSprite, true).raycastTarget = false;
                var picture = Art("Picture", cut, "Cutscene/comicPanel" + (i + 1)).rectTransform;
                Stretch(picture);
                picture.offsetMin = Vector2.one * 10f;
                picture.offsetMax = Vector2.one * -10f;
            }

            var skip = NewRect("Skip", panel);
            Place(skip, Vector2.one, Vector2.one * 0.5f, new Vector2(-80f, -80f), Vector2.one * 112f);
            var skipBack = AddImage(skip, new Color32(43, 29, 38, 230), circleSprite, false);
            var skipButton = skip.gameObject.AddComponent<Button>();
            skipButton.targetGraphic = skipBack;
            skipButton.navigation = new Navigation { mode = Navigation.Mode.None };
            skipButton.onClick.AddListener(EndComic);
            var mark = NewText(skip, "Mark", "\u00BB", 80, Cream, TextAnchor.MiddleCenter);
            mark.horizontalOverflow = HorizontalWrapMode.Overflow;
            comic.SetActive(false);
        }

        // 시작 버튼: 로고 거위의 꽥 연출부터. 만화를 켰으면 연출 뒤에 만화를 보여 준다.
        void OnPlayPressed()
        {
            if (game.State != GameState.Ready || game.TitleSettingsOpen || wardrobe.activeSelf || comic.activeSelf) return;
            game.ComicPending = config.showComic;
            game.BeginIntro();
        }

        void OpenComic()
        {
            foreach (var cut in comicCuts) cut.gameObject.SetActive(false);
            comicStep = 0;
            comic.SetActive(true);
            AdvanceComic();
        }

        // 누를 때마다 다음 컷. 마지막 컷 다음에 한 번 더 누르면 시작한다.
        void AdvanceComic()
        {
            if (comicStep > 0 && Time.unscaledTime - comicShownAt[comicStep - 1] < 0.25f) return;
            if (comicStep >= comicCuts.Length)
            {
                EndComic();
                return;
            }
            comicCuts[comicStep].gameObject.SetActive(true);
            comicShownAt[comicStep] = Time.unscaledTime;
            comicStep++;
            UpdateComic();
        }

        void EndComic()
        {
            comic.SetActive(false);
            game.BeginLoading();
        }

        void UpdateComic()
        {
            if (!comic.activeSelf)
            {
                if (game.ComicPending && game.State == GameState.Intro && game.IntroTime >= GameManager.ComicAt) OpenComic();
                return;
            }
            if (game.State != GameState.Intro || !game.ComicPending)
            {
                comic.SetActive(false);
                return;
            }
            // 아무것도 누르지 않으면 정해진 시간마다 알아서 넘긴다.
            if (comicStep > 0 && config.comicAutoTime > 0f &&
                Time.unscaledTime - comicShownAt[comicStep - 1] >= config.comicAutoTime)
            {
                AdvanceComic();
                return;
            }
            for (int i = 0; i < comicStep; i++)
            {
                float age = Time.unscaledTime - comicShownAt[i];
                float k = Mathf.Clamp01(age / 0.35f);
                float ease = 1f - (1f - k) * (1f - k) * (1f - k);
                // 왼쪽과 오른쪽에서 번갈아 미끄러져 들어온다.
                comicCuts[i].anchoredPosition = new Vector2((i % 2 == 0 ? -1f : 1f) * (1f - ease) * 500f, (1 - i) * 526f);
                comicCuts[i].localScale = Vector3.one * Mathf.Lerp(0.85f, 1f, ease);
                float shake = Mathf.Clamp01(1f - age / 0.55f);
                comicCuts[i].localRotation = Quaternion.Euler(0f, 0f, ComicTilt[i] + Mathf.Sin(age * 38f) * (i == 1 ? 5f : 2f) * shake);
            }
        }

        // ---------------------------------------------------------------- 결과 그림과 팝업

        RawImage resultPicture;
        Image resultShade;
        RectTransform resultPopup;
        GameObject resultCheck, resultCross;
        Text resultTime, resultDistance;
        float resultShownAt;

        // 게임 화면과 같은 9:16 영역. 넓은 창에서도 그림과 창이 화면 밖으로 커지지 않는다.
        static RectTransform PortraitFrame(string name, RectTransform parent)
        {
            var frame = NewRect(name, parent);
            var fit = frame.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = FrameAspect;
            return frame;
        }

        static Image PopupImage(string name, RectTransform parent, string asset, Vector2 anchor, Vector2 position, Vector2 size)
        {
            var rect = NewRect(name, parent);
            Place(rect, anchor, Vector2.one * 0.5f, position, size);
            var image = AddImage(rect, Color.white, Resources.Load<Sprite>("Popup/" + asset), false);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        // [그림] 그림 위로 잠시 뒤 어두운 막과 팝업이 뜬다. 끝 연출을 끄면 팝업만 바로 뜬다.
        void BuildResult(RectTransform result)
        {
            var frame = PortraitFrame("ResultFrame", result);
            resultPicture = Art("ResultPicture", frame, "Cutscene/caughtPicture");
            Stretch(resultPicture.rectTransform);
            var shade = NewRect("Shade", result);
            Bleed(shade);
            resultShade = AddImage(shade, Color.clear, null, false);
            resultShade.raycastTarget = false;

            var content = PortraitFrame("PopupFrame", result);
            resultPopup = NewRect("Popup", content);
            Place(resultPopup, Vector2.one * 0.5f, Vector2.one * 0.5f, new Vector2(0f, 40f), new Vector2(800f, 852f));
            // 위에서부터 테두리 45, 그 안의 여백과 요소 사이 간격은 모두 38이다.
            var panel = AddImage(resultPopup, Color.white, Resources.Load<Sprite>("Popup/panelFrame"), true);
            panel.pixelsPerUnitMultiplier = 0.7f;

            // 위: 농부 [✓/✗] 거위. 그림의 연기를 뺀 몸 끝이 아래 칸의 좌우 끝(±280)에 닿게 놓는다.
            var top = new Vector2(0.5f, 1f);
            var farmerRect = NewRect("Farmer", resultPopup);
            Place(farmerRect, top, Vector2.one * 0.5f, new Vector2(-216.7f, -197f), Vector2.one * 200f);
            AddImage(farmerRect, Color.white, Sticker("gauge_farmer"), false).preserveAspect = true;
            var gooseRect = NewRect("Goose", resultPopup);
            Place(gooseRect, top, Vector2.one * 0.5f, new Vector2(192.5f, -197f), Vector2.one * 200f);
            AddImage(gooseRect, Color.white, Sticker("gauge_goose"), false).preserveAspect = true;
            var check = NewRect("Check", resultPopup);
            Place(check, top, Vector2.one * 0.5f, new Vector2(0f, -197f), Vector2.one * 130f);
            resultCheck = check.gameObject;
            var bend = new Vector2(-15f, -34f);
            Stroke(check, new Vector2(-51f, 2f), bend);
            Stroke(check, bend, new Vector2(51f, 34f));
            resultCross = PopupImage("Cross", resultPopup, "crossIcon", top, new Vector2(0f, -197f), Vector2.one * 130f).gameObject;

            resultTime = ResultRow("Time", "hourglassIcon", -379f);
            resultDistance = ResultRow("Distance", "footprintIcon", -529f); // 단위(m) 대신 발바닥

            PopupButton("Retry", "restartIcon", -112f, game.RestartFromMenu);
            PopupButton("Home", "homeIcon", 112f, game.ResetRun);
        }

        // 양 끝이 둥근 선. 이어 그리면 꺾이는 곳이 끊기지 않는다.
        void Stroke(RectTransform parent, Vector2 from, Vector2 to)
        {
            var green = new Color32(62, 160, 62, 255);
            var rect = NewRect("Stroke", parent);
            var delta = to - from;
            Place(rect, Vector2.one * 0.5f, Vector2.one * 0.5f, (from + to) * 0.5f, new Vector2(delta.magnitude, 30f));
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            AddImage(rect, green, null, false).raycastTarget = false;
            foreach (var end in new[] { from, to })
            {
                var cap = NewRect("Cap", parent);
                Place(cap, Vector2.one * 0.5f, Vector2.one * 0.5f, end, Vector2.one * 30f);
                AddImage(cap, green, circleSprite, false).raycastTarget = false;
            }
        }
        Text ResultRow(string name, string icon, float y)
        {
            var row = NewRect(name, resultPopup);
            Place(row, new Vector2(0.5f, 1f), Vector2.one * 0.5f, new Vector2(0f, y), new Vector2(560f, 116f));
            AddImage(row, Color.white, Resources.Load<Sprite>("Popup/settingsRow"), true).raycastTarget = false;
            PopupImage("Icon", row, icon, new Vector2(0f, 0.5f), new Vector2(86f, 0f), Vector2.one * 92f);
            return NewText(row, "Value", "", 68, new Color32(92, 44, 18, 255), TextAnchor.MiddleCenter);
        }

        void PopupButton(string name, string icon, float x, UnityEngine.Events.UnityAction click)
        {
            var rect = NewRect(name, resultPopup);
            Place(rect, new Vector2(0.5f, 0f), Vector2.one * 0.5f, new Vector2(x, 161f), Vector2.one * 140f);
            var button = rect.gameObject.AddComponent<Button>();
            AddImage(rect, Color.clear, null, false); // 누르는 영역
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(click);
            button.targetGraphic = PopupImage("Icon", rect, icon, Vector2.one * 0.5f, Vector2.zero, Vector2.one * 140f);
        }

        // 끝 연출(3D)이 끝나면 그림이 뜨고, 잠시 뒤에 팝업이 톡 튀어나온다.
        void UpdateResult()
        {
            bool ended = game.State == GameState.Caught || game.State == GameState.Escaped;
            bool show = ended && !game.SceneRunning;
            bool caught = game.State == GameState.Caught;
            if (resultPanel.activeSelf != show)
            {
                resultPanel.SetActive(show);
                resultShownAt = Time.unscaledTime;
                if (show)
                {
                    resultPicture.texture = Resources.Load<Texture2D>(caught ? "Cutscene/caughtPicture" : "Cutscene/escapedPicture");
                    resultCheck.SetActive(caught);
                    resultCross.SetActive(!caught);
                    int seconds = Mathf.FloorToInt(game.Elapsed);
                    resultTime.text = seconds / 60 + ":" + (seconds % 60).ToString("00");
                    resultDistance.text = Mathf.RoundToInt(game.RunDistance).ToString();
                }
            }
            if (!show) return;
            bool picture = game.HasEndScene;
            resultPicture.gameObject.SetActive(picture);
            float age = Time.unscaledTime - resultShownAt;
            float zoom = Mathf.Clamp01(age / 0.6f);
            resultPicture.color = new Color(1f, 1f, 1f, Mathf.Clamp01(zoom * 3f));
            resultPicture.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.12f, BleedScale, 1f - (1f - zoom) * (1f - zoom));
            float delay = picture ? config.resultPopupDelay : 0f;
            float p = Mathf.Clamp01((age - delay) / 0.35f);
            resultPopup.gameObject.SetActive(age >= delay);
            resultShade.color = new Color(0f, 0f, 0f, 0.6f * (picture ? p : 1f));
            // 살짝 넘쳤다가 제자리로 (EaseOutBack)
            float back = p - 1f;
            resultPopup.localScale = Vector3.one * (picture ? Mathf.Max(0.001f, 1f + back * back * (2.7f * back + 1.7f)) : 1f);
        }

        // ---------------------------------------------------------------- 옷장(스킨)

        GameObject wardrobe;
        int wardrobeKind; // 0 농부, 1 거위, 2 맵
        readonly System.Collections.Generic.List<Transform> mapChunks = new System.Collections.Generic.List<Transform>();
        RawImage wardrobeView;
        Text wardrobeIndex;
        readonly Image[] wardrobeTabs = new Image[3];
        Transform previewStage, previewPivot;
        Camera previewCamera;
        RenderTexture previewTexture;
        GameObject previewHolder;

        void BuildWardrobe(RectTransform parent)
        {
            var panel = NewRect("Wardrobe", parent);
            Bleed(panel);
            wardrobe = panel.gameObject;
            AddImage(panel, new Color(0f, 0f, 0f, 0.65f), null, false);
            // 9:16 영역 안에, 설정창과 비슷한 크기로 놓는다.
            panel = PortraitFrame("WardrobeFrame", panel);
            var box = NewRect("WardrobeBox", panel);
            SetAnchors(box, Vector2.one * 0.09f, Vector2.one * 0.91f);
            panel = box;

            // 설정창과 같은 나무 판 (720x1280 기준)
            Piece(panel, "Inner", "PanelInner", 74, 290, 572, 700);
            Piece(panel, "Rim", "PanelRim", 45, 262, 630, 765);

            for (int i = 0; i < wardrobeTabs.Length; i++)
            {
                int kind = i;
                var tab = NewRect(i == 0 ? "FarmerTab" : i == 1 ? "GooseTab" : "MapTab", panel);
                Region(tab, (140f + i * 148f) / 720f, 212f / 1280f, 144f / 720f, 144f / 1280f);
                // 바깥 갈색 원이 테두리, 안쪽 원이 선택 색이다.
                var border = AddImage(tab, new Color32(120, 62, 24, 255), circleSprite, false);
                var fill = NewRect("Fill", tab);
                Stretch(fill);
                fill.offsetMin = Vector2.one * 11f;
                fill.offsetMax = Vector2.one * -11f;
                wardrobeTabs[i] = AddImage(fill, Cream, circleSprite, false);
                wardrobeTabs[i].raycastTarget = false;
                var button = tab.gameObject.AddComponent<Button>();
                button.targetGraphic = border;
                button.transition = Selectable.Transition.None;
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => { wardrobeKind = kind; RefreshWardrobe(); });
                if (i < 2) Icon(tab, Sticker(i == 1 ? "gauge_goose" : "gauge_farmer"), 0.5f, i == 1 ? 108f : 120f);
                else
                {
                    var house = Art("Icon", tab, "Title/HomeIcon").rectTransform;
                    SetAnchors(house, Vector2.one * 0.22f, Vector2.one * 0.78f);
                }
            }

            wardrobeView = Art("Preview", panel, "");
            // 캐릭터는 좌우로 끌어 돌려 볼 수 있다. 한 번 끌면 저절로 흔들리던 것은 멈춘다.
            wardrobeView.raycastTarget = true;
            wardrobeView.gameObject.AddComponent<HonkDragRotate>().Dragged = TurnPreview;
            Region(wardrobeView.rectTransform, 160f / 720f, 372f / 1280f, 400f / 720f, 520f / 1280f);

            for (int side = -1; side <= 1; side += 2)
            {
                int step = side;
                var arrow = ArtButton(side < 0 ? "Previous" : "Next", panel, "Wardrobe/arrowButton", () => StepSkin(step));
                var rect = (RectTransform)arrow.transform;
                Region(rect, (360f + side * 208f - 41f) / 720f, 591f / 1280f, 82f / 720f, 82f / 1280f);
                if (side < 0) rect.localScale = new Vector3(-1f, 1f, 1f); // 오른쪽 버튼의 좌우 거울상 (빛은 위에서)
            }

            var index = NewRect("Index", panel);
            Region(index, 260f / 720f, 904f / 1280f, 200f / 720f, 64f / 1280f);
            wardrobeIndex = NewText(index, "Number", "", 64, new Color32(92, 44, 18, 255), TextAnchor.MiddleCenter);

            var close = NewRect("CloseWardrobe", panel);
            Region(close, 590f / 720f, 244f / 1280f, 90f / 720f, 90f / 1280f);
            var closeImage = AddImage(close, Color.clear, null, false);
            var closeButton = close.gameObject.AddComponent<Button>();
            closeButton.targetGraphic = closeImage;
            closeButton.navigation = new Navigation { mode = Navigation.Mode.None };
            closeButton.onClick.AddListener(CloseWardrobe);
            foreach (var part in new[] { "CloseInner", "CloseRim", "CloseX" })
            {
                var image = Art(part, close, "Title/Set/" + part).rectTransform;
                float inset = part == "CloseInner" ? 0.1f : part == "CloseX" ? 0.26f : 0f;
                SetAnchors(image, Vector2.one * inset, Vector2.one * (1f - inset));
            }
            wardrobe.SetActive(false);
        }

        void OpenWardrobe()
        {
            if (game.State != GameState.Ready || game.TitleSettingsOpen || comic.activeSelf) return;
            wardrobe.SetActive(true);
            EnsurePreview();
            previewCamera.enabled = true;
            RefreshWardrobe();
        }

        void CloseWardrobe()
        {
            wardrobe.SetActive(false);
            if (previewCamera) previewCamera.enabled = false;
            if (previewHolder) Destroy(previewHolder);
            mapChunks.Clear();
        }

        void StepSkin(int direction)
        {
            if (wardrobeKind == 2)
            {
                int maps = HonkSkins.MapNames.Length;
                HonkSkins.SelectMap((HonkSkins.MapSelected + direction + maps) % maps);
                game.ApplyMapSkin();
            }
            else
            {
                bool goose = wardrobeKind == 1;
                int count = HonkSkins.Count(goose);
                HonkSkins.Select(goose, (HonkSkins.Selected(goose) + direction + count) % count);
                game.ApplySkins();
            }
            RefreshWardrobe();
        }

        void RefreshWardrobe()
        {
            for (int i = 0; i < wardrobeTabs.Length; i++)
            {
                bool on = i == wardrobeKind;
                wardrobeTabs[i].color = on ? Orange : Cream;
                wardrobeTabs[i].transform.parent.localScale = Vector3.one * (on ? 1.1f : 0.9f);
            }
            bool map = wardrobeKind == 2, goose = wardrobeKind == 1;
            wardrobeIndex.text = map ? (HonkSkins.MapSelected + 1) + "/" + HonkSkins.MapNames.Length :
                (HonkSkins.Selected(goose) + 1) + "/" + HonkSkins.Count(goose);
            previewCamera.backgroundColor = map ? new Color32(158, 216, 245, 255) : new Color32(255, 232, 186, 255);
            // 맵은 당겨 찍어서 길 끝(조각이 새로 붙는 곳)과 양옆의 빈 곳이 화면에 들어오지 않게 한다.
            previewCamera.fieldOfView = map ? 19f : 28f;

            // 게임과 같은 모델을 따로 만들어 세운다.
            if (previewHolder) Destroy(previewHolder);
            previewHolder = new GameObject("Holder");
            previewHolder.transform.SetParent(previewPivot, false);
            mapChunks.Clear();
            previewPivot.localRotation = Quaternion.identity;
            previewTurned = false;
            if (map)
            {
                BuildMapPreview();
                return;
            }
            if (goose) GooseModel.Attach(previewHolder.transform);
            else
            {
                FarmerModel.Attach(previewHolder.transform);
                // 게임에서는 크게 쓰지만 미리보기 창에는 다 들어오게 줄인다.
                previewHolder.transform.localScale = Vector3.one * (3.35f / FarmerModel.Scale);
                // 산타 모자까지 보이게 아래로 내린다.
                previewHolder.transform.localPosition = new Vector3(0f, -0.45f, 0f);
            }
            HonkSkins.Apply(previewHolder.transform, goose);
        }

        // 실제 길 조각을 작게 이어 놓고 달릴 때처럼 흘려보낸다.
        void BuildMapPreview()
        {
            var stage = previewHolder.transform;
            stage.localPosition = new Vector3(0f, 0.25f, 2.2f);
            stage.localRotation = Quaternion.Euler(-22f, 180f, 0f); // 게임 카메라처럼 내려다보이게
            stage.localScale = Vector3.one * 0.08f; // 레인 폭이 넓은 만큼 팀원 빌드(0.1)보다 작게
            float length = game.track.ChunkLength;
            for (int i = 0; i < 7; i++)
            {
                var chunk = game.track.MakePreviewChunk(stage, i).transform;
                chunk.localPosition = new Vector3(0f, 0f, (i - 1) * length);
                mapChunks.Add(chunk);
            }
        }

        void ScrollMapPreview()
        {
            float length = game.track.ChunkLength;
            float step = config.farmerSpeed * Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            foreach (var chunk in mapChunks)
            {
                var p = chunk.localPosition;
                p.z -= step;
                if (p.z < -1.5f * length) p.z += length * mapChunks.Count;
                chunk.localPosition = p;
            }
        }

        void EnsurePreview()
        {
            if (previewStage) return;
            previewStage = new GameObject("WardrobePreview").transform;
            previewStage.position = new Vector3(0f, -500f, 0f); // 게임 카메라에 안 잡히는 곳
            previewPivot = new GameObject("Pivot").transform;
            previewPivot.SetParent(previewStage, false);
            var lens = new GameObject("PreviewCamera");
            lens.transform.SetParent(previewStage, false);
            lens.transform.localPosition = new Vector3(0f, 1.7f, 6.6f);
            lens.transform.LookAt(previewStage.position + Vector3.up * 1.15f);
            previewCamera = lens.AddComponent<Camera>();
            previewCamera.clearFlags = CameraClearFlags.SolidColor;
            previewCamera.backgroundColor = new Color32(255, 232, 186, 255);
            previewCamera.fieldOfView = 28f;
            previewCamera.farClipPlane = 30f;
            previewTexture = new RenderTexture(400, 520, 16);
            previewCamera.targetTexture = previewTexture;
            wardrobeView.texture = previewTexture;
        }

        bool previewTurned;

        // 화면 높이만큼 끌면 한 바퀴 반. 오른쪽으로 끌면 앞면이 오른쪽으로 돈다.
        void TurnPreview(float drag)
        {
            if (wardrobeKind == 2 || !previewPivot) return;
            previewTurned = true;
            previewPivot.Rotate(0f, -drag * 540f, 0f, Space.Self);
        }

        void UpdateWardrobe()
        {
            if (!wardrobe.activeSelf) return;
            if (game.State != GameState.Ready || game.TitleSettingsOpen) CloseWardrobe();
            else if (wardrobeKind == 2) ScrollMapPreview();
            else if (!previewTurned) previewPivot.localRotation = Quaternion.Euler(0f, Mathf.Sin(Time.unscaledTime * 0.9f) * 55f, 0f);
        }

        void OnDestroy()
        {
            if (previewTexture) previewTexture.Release();
            if (previewStage) Destroy(previewStage.gameObject);
        }
    }
}
using System;
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Honk
{
    /// <summary>3D 모델 한 칸. 프리팹을 비워 두면 기본 도형 모델(Placeholder)을 그대로 쓴다.</summary>
    [Serializable]
    public class ModelSlot
    {
        [Tooltip("넣을 3D 모델(프리팹 또는 FBX). 비워 두면 기본 도형 모델을 쓴다.")]
        public GameObject prefab;
        [Tooltip("모델 위치 보정(로컬, m)")]
        public Vector3 positionOffset;
        [Tooltip("모델 회전 보정(도). 모델이 뒤를 보고 있으면 Y를 180으로.")]
        public Vector3 rotationOffset;
        [Tooltip("모델 크기 배율")]
        public float scale = 1f;
        [Tooltip("켜면 판정 상자(BoxCollider) 크기를 아래 값으로 바꾼다. 장애물에만 해당.")]
        public bool overrideCollider;
        public Vector3 colliderSize = new Vector3(1.7f, 1f, 1f);

        public bool HasModel => prefab != null;
    }

    /// <summary>
    /// 게임에 들어가는 아트를 한곳에서 관리하는 에셋.
    /// 3D 모델(농부, 거위, 장애물, 길, 아이템)과 UI 아이콘 이미지를 인스펙터에서 끌어다 넣는다.
    /// 비어 있는 칸은 기본 도형 모델 / 코드로 그린 아이콘을 쓴다.
    /// </summary>
    [CreateAssetMenu(menuName = "Honk/Art Set", fileName = "HonkArt")]
    public class HonkArtSet : ScriptableObject
    {
        [Header("3D 캐릭터 (앞쪽이 +Z를 보게)")]
        public ModelSlot farmer = new ModelSlot();
        public ModelSlot goose = new ModelSlot();

        [Header("3D 장애물")]
        [Tooltip("점프로 넘는 장애물")]
        public ModelSlot hayBale = new ModelSlot();
        [Tooltip("레인을 바꿔 피하는 장애물")]
        public ModelSlot cart = new ModelSlot();
        [Tooltip("밟으면 느려지는 바닥")]
        public ModelSlot mudPuddle = new ModelSlot();
        [Tooltip("거위가 떨어뜨리는 깃털 뭉치 (밟으면 느려짐)")]
        public ModelSlot featherPile = new ModelSlot();

        [Header("3D 길 조각 (길이 = 설정의 Chunk Length, 기본 20m)")]
        public ModelSlot ground = new ModelSlot();
        [Tooltip("길가 배경: 헛간. 길 조각 몇 개마다 한 번씩 길 옆 멀찍이 놓인다 (비우면 안 나옴)")]
        public ModelSlot sceneryBarn = new ModelSlot();
        [Tooltip("길가 배경: 사과나무. 울타리 바깥에 드문드문 놓인다")]
        public ModelSlot sceneryTree = new ModelSlot();
        [Tooltip("길가 배경: 사과 상자. 울타리 바로 바깥에 가끔 놓인다")]
        public ModelSlot sceneryBox = new ModelSlot();
        [Tooltip("기본 길 바닥에 입히는 그림 (세로로 긴 그림. 길 한 조각에 한 장씩 이어 붙는다). 비우면 단색 흙길")]
        public Sprite groundTexture;
        [Tooltip("길 양옆 잔디에 입히는 그림 두 장. 길 조각마다 번갈아 나온다 (한 장만 넣으면 그것만)")]
        public Sprite grassTextureA;
        public Sprite grassTextureB;
        [Tooltip("길 양쪽 가장자리에 덮는 그림: 풀(또는 눈)이 길 안쪽으로 들쭉날쭉 번져 들어온 모양. 세로로 긴 그림, 오른쪽이 풀이고 왼쪽은 투명")]
        public Sprite roadEdge;
        [Tooltip("잔디 그림을 가로로 몇 번 이어 붙일지 (잔디 판 너비 40m 기준)")]
        public float grassTilesAcross = 4f;

        [Header("3D 아이템 상자 (길 위에서 줍는 것)")]
        public ModelSlot netPickup = new ModelSlot();
        public ModelSlot megaphonePickup = new ModelSlot();
        public ModelSlot cornPickup = new ModelSlot();

        [Header("3D 던지는 물건")]
        public ModelSlot netProjectile = new ModelSlot();
        public ModelSlot megaphoneWave = new ModelSlot();
        public ModelSlot cornProjectile = new ModelSlot();

        [Header("애니메이션 파라미터 (모델에 Animator가 있을 때만, 없는 이름은 무시)")]
        [Tooltip("Float: 달리는 속도(m/s)")]
        public string speedParam = "Speed";
        [Tooltip("Bool: 점프 중")]
        public string jumpParam = "Jump";
        [Tooltip("Trigger: 농부가 넘어짐")]
        public string stumbleTrigger = "Stumble";
        [Tooltip("Trigger: 농부가 아이템을 던짐")]
        public string throwTrigger = "Throw";
        [Tooltip("Trigger: 농부가 거위를 잡음")]
        public string caughtTrigger = "Caught";
        [Tooltip("Bool: 거위가 멈칫함(확성기, 부딪힘)")]
        public string stunnedParam = "Stunned";
        [Tooltip("Bool: 거위가 옥수수를 먹는 중")]
        public string eatingParam = "Eating";
        [Tooltip("Bool: 거위가 투망에 걸림")]
        public string nettedParam = "Netted";
        [Tooltip("Bool: 거위가 수레를 날아서 넘는 중(푸드덕)")]
        public string flyParam = "Fly";
        [Tooltip("Float: 거위 달리기 재생 배율 (멈추면 0, 평소 1 근처, 가속하면 커짐). 달리기 상태의 Speed Multiplier로 쓰면 된다")]
        public string runRateParam = "RunRate";

        [Header("UI 아이콘 이미지 (비우면 기본 그림)")]
        public Sprite gooseIcon;
        public Sprite farmerIcon;
        [Tooltip("확성기를 쓸 때 왼쪽 위에 뜨는 화난 농부")]
        public Sprite angryFarmerIcon;
        public Sprite netIcon;
        public Sprite megaphoneIcon;
        public Sprite cornIcon;
        public Sprite featherIcon;
        public Sprite starIcon;
        public Sprite checkIcon;
        public Sprite crossIcon;
        public Sprite hourglassIcon;
        public Sprite lightningIcon;
        public Sprite restartIcon;
        public Sprite tapIcon;
        [Tooltip("시작 화면: 좌우 스와이프")]
        public Sprite swipeIcon;
        [Tooltip("시작 화면: 위로 스와이프(점프)")]
        public Sprite jumpIcon;
        [Tooltip("시작 화면: 점프로 넘는 장애물")]
        public Sprite hayIcon;
        [Tooltip("오른쪽 위 설정 버튼")]
        public Sprite settingsIcon;
        [Tooltip("설정창: 이어하기")]
        public Sprite resumeIcon;
        [Tooltip("설정창: 소리 켜짐")]
        public Sprite soundOnIcon;
        [Tooltip("설정창: 소리 꺼짐")]
        public Sprite soundOffIcon;
        [Tooltip("설정창: 처음 화면으로")]
        public Sprite homeIcon;
        [Tooltip("확성기에 놀란 거위 (오른쪽 위)")]
        public Sprite gooseSurprisedIcon;
        [Tooltip("옥수수에 군침 흘리는 거위 (오른쪽 위)")]
        public Sprite gooseDroolIcon;
        [Tooltip("투망을 피하고 비웃는 거위 (오른쪽 위)")]
        public Sprite gooseMockIcon;
        [Tooltip("투망에 걸린 거위 (오른쪽 위)")]
        public Sprite gooseNettedIcon;
        [Tooltip("깃털을 떨어뜨리며 메롱하는 거위 (오른쪽 위)")]
        public Sprite gooseFeatherDropIcon;
        [Tooltip("깃털 더미에서 손 흔드는 농부 (왼쪽 위)")]
        public Sprite farmerFeathersIcon;
        [Tooltip("진흙을 밟고 곤란한 농부 (왼쪽 위)")]
        public Sprite farmerMudIcon;
        [Tooltip("장애물에 부딪혀 어지러운 농부 (왼쪽 위)")]
        public Sprite farmerDizzyIcon;
        [Tooltip("거위가 가속할 때 (오른쪽 위). 지금은 비웃는 거위 그림을 재활용")]
        public Sprite gooseBoostIcon;

        [Header("설정창 아이콘")]
        [Tooltip("효과음 줄 아이콘")]
        public Sprite sfxIcon;
        [Tooltip("배경음악 줄 아이콘")]
        public Sprite musicIcon;
        [Tooltip("진동 줄 아이콘")]
        public Sprite vibrateIcon;
        [Tooltip("켜짐 스위치")]
        public Sprite toggleOn;
        [Tooltip("꺼짐 스위치")]
        public Sprite toggleOff;
        [Tooltip("설정창 위쪽 제목 판 (톱니까지 그려진 그림). 비우면 톱니 아이콘만")]
        public Sprite settingsHeader;
        [Tooltip("설정 줄 바탕 (좌우 9-slice). 비우면 옅은 갈색 둥근 상자")]
        public Sprite settingsRow;
        [Tooltip("설정창 닫기 버튼 (X까지 그려진 그림). 비우면 빨간 원 + X")]
        public Sprite closeButton;

        [Header("메인 화면")]
        [Tooltip("메인 화면 배경 (세로 9:16)")]
        public Sprite menuBackground;
        [Tooltip("시작 연출에서 로고 간판 뒤에서 갑자기 튀어나와 꽥 하는 거위")]
        public Sprite introGoose;
        [Tooltip("로고 그림 안에서 거위가 놓이는 자리 (0~1, 왼쪽 아래 기준 x, y, 너비, 높이)")]
        public Rect logoGooseArea = new Rect(0.0989f, 0.6483f, 0.247f, 0.3649f);
        [Tooltip("로고 그림 안에서 꽥 효과선이 놓이는 자리 (0~1)")]
        public Rect logoBurstArea = new Rect(0.3139f, 0.8923f, 0.0968f, 0.1571f);
        [Tooltip("꽥! 효과선")]
        public Sprite honkBurst;
        [Tooltip("메인 화면에서 달리는 농부")]
        public Sprite menuFarmer;
        [Tooltip("메인 화면에서 도망치는 거위")]
        public Sprite menuGoose;
        [Tooltip("메인 화면: 농부 발밑에서 피어오르는 먼지 (배경에서 떼어 낸 그림)")]
        public Sprite menuDustFarmer;
        public Rect menuDustFarmerArea = new Rect(0.0167f, 0.3161f, 0.2148f, 0.0536f);
        [Tooltip("메인 화면: 거위 뒤에서 피어오르는 먼지")]
        public Sprite menuDustGoose;
        public Rect menuDustGooseArea = new Rect(0.4731f, 0.3135f, 0.1269f, 0.063f);
        [Tooltip("큰 시작 버튼 (노란 버튼)")]
        public Sprite playButton;
        [Tooltip("나가기 버튼")]
        public Sprite exitIcon;

        [Tooltip("켜면 농부와 거위 그림을 배경 위 정해진 자리에 따로 띄워 좌우로 살짝 움직인다 (배경에는 둘이 없어야 함). 끄면 배경 그림만 쓴다")]
        public bool menuCharactersSeparate = true;
        [Tooltip("배경 그림 안에서 농부가 놓이는 자리 (0~1, 왼쪽 아래 기준 x, y, 너비, 높이)")]
        public Rect menuFarmerArea = new Rect(0.0657f, 0.3052f, 0.4f, 0.2911f);
        [Tooltip("배경 그림 안에서 거위가 놓이는 자리 (0~1)")]
        public Rect menuGooseArea = new Rect(0.5685f, 0.3172f, 0.313f, 0.2115f);
        [Tooltip("켜면 시작 버튼 그림(playButton)에 나무 틀까지 그려져 있는 것으로 보고, 뒤에 나무 패널을 깔지 않는다")]
        public bool playButtonIncludesFrame = true;

        [Header("로딩 화면 (앱을 켜면 처음에 한 번. 배경을 비우면 로딩 화면 없음)")]
        public Sprite loadingBackground;
        [Tooltip("로딩 막대의 틀")]
        public Sprite loadingTrack;
        [Tooltip("로딩 막대를 채우는 그림 (왼쪽부터 차오름)")]
        public Sprite loadingFill;
        [Tooltip("막대 위를 달리는 작은 농부 (오른쪽을 보는 그림)")]
        public Sprite loadingFarmer;
        [Tooltip("막대 위를 도망가는 작은 거위 (오른쪽을 보는 그림)")]
        public Sprite loadingGoose;

        [Header("시작 만화 (시작 버튼을 누르면 클릭할 때마다 한 컷씩. 비우면 만화 없이 바로 시작)")]
        public Sprite comicPanel1;
        public Sprite comicPanel2;
        public Sprite comicPanel3;

        [Header("결과 화면")]
        [Tooltip("거위를 놓쳤을 때 결과 화면에 가득 띄우는 그림 (세로 9:16). 비우면 기본 아이콘")]
        public Sprite escapedPicture;
        [Tooltip("거위를 잡았을 때 결과창에 화면 가득 뜨는 그림 (세로 9:16)")]
        public Sprite caughtPicture;

        [Header("소리")]
        [Tooltip("배경음악 (반복 재생)")]
        public AudioClip music;
        [Tooltip("시작 연출에서 거위가 꽥 하는 소리")]
        public AudioClip honkSound;

        [Header("UI 기타")]
        [Tooltip("시작 화면 로고 이미지. 비우면 HONK! 글자")]
        public Sprite logo;
        [Tooltip("결과창에서 달린 거리 숫자 뒤에 붙는 거위 발바닥 표시 (m 대신). 비우면 m 글자")]
        public Sprite footprintIcon;

        [Header("옷장 (스킨)")]
        [Tooltip("농부 스킨 텍스처 목록. 0번이 기본. Art/Models/Farmer 폴더의 Farmer.png, Farmer_*.png 가 자동으로 들어간다")]
        public Texture2D[] farmerSkins;
        [Tooltip("거위 스킨 텍스처 목록. 0번이 기본. Art/Models/Goose 폴더의 Goose.png, Goose_*.png 가 자동으로 들어간다")]
        public Texture2D[] gooseSkins;
        [Tooltip("맵 스킨 목록 (기본 맵 말고 추가로 고를 수 있는 것들). Icons의 groundTexture_이름 / grassTextureA_이름 / grassTextureB_이름, Models/Scenery의 Barn_이름 / AppleTree_이름 / AppleBox_이름 그림이 이름별로 자동으로 묶여 들어간다")]
        public MapSkin[] mapSkins;
        [Tooltip("메인 화면의 옷장 버튼 (버튼 모양까지 그려진 그림)")]
        public Sprite wardrobeButton;
        [Tooltip("옷장에서 스킨을 넘기는 화살표 버튼 (오른쪽을 가리키는 그림)")]
        public Sprite arrowButton;

        [Tooltip("잡을 수 있을 때 거위 위에 뜨는 화살표 (아래를 가리키는 그림). 비우면 글자 화살표")]
        public Sprite catchArrow;
        [Tooltip("설정창 나무 패널 (9-slice 테두리 설정된 스프라이트). 비우면 어두운 둥근 상자")]
        public Sprite panelFrame;
        [Tooltip("켜면 버튼 그림(설정, 이어하기, 처음부터, 처음 화면, 소리)이 버튼 모양까지 들어 있는 것으로 보고 뒤쪽 색 원을 숨깁니다")]
        public bool buttonIconsIncludeBackground = true;
        [Tooltip("화난 농부 말풍선 기호")]
        public string curseText = "#$@#!!";
        [Tooltip("숫자, 기호에 쓸 폰트. 비우면 Unity 기본 폰트")]
        public Font numberFont;

        public Sprite GetIcon(IconId id)
        {
            switch (id)
            {
                case IconId.Goose: return gooseIcon;
                case IconId.Farmer: return farmerIcon;
                case IconId.AngryFarmer: return angryFarmerIcon;
                case IconId.Net: return netIcon;
                case IconId.Megaphone: return megaphoneIcon;
                case IconId.Corn: return cornIcon;
                case IconId.Feather: return featherIcon;
                case IconId.Star: return starIcon;
                case IconId.Check: return checkIcon;
                case IconId.Cross: return crossIcon;
                case IconId.Hourglass: return hourglassIcon;
                case IconId.Lightning: return lightningIcon;
                case IconId.Restart: return restartIcon;
                case IconId.Tap: return tapIcon;
                case IconId.ArrowsLR: return swipeIcon;
                case IconId.ArrowUp: return jumpIcon;
                case IconId.Hay: return hayIcon;
                case IconId.Settings: return settingsIcon;
                case IconId.Resume: return resumeIcon;
                case IconId.SoundOn: return soundOnIcon;
                case IconId.SoundOff: return soundOffIcon;
                case IconId.Home: return homeIcon;
                case IconId.GooseSurprised: return gooseSurprisedIcon;
                case IconId.GooseDrool: return gooseDroolIcon;
                case IconId.GooseMock: return gooseMockIcon;
                case IconId.GooseNetted: return gooseNettedIcon;
                case IconId.GooseFeatherDrop: return gooseFeatherDropIcon;
                case IconId.FarmerFeathers: return farmerFeathersIcon;
                case IconId.FarmerMud: return farmerMudIcon;
                case IconId.FarmerDizzy: return farmerDizzyIcon;
                case IconId.GooseBoost: return gooseBoostIcon ? gooseBoostIcon : gooseMockIcon;
                case IconId.Sfx: return sfxIcon;
                case IconId.Music: return musicIcon;
                case IconId.Vibrate: return vibrateIcon;
                case IconId.Exit: return exitIcon;
                default: return null;
            }
        }
    }

    /// <summary>
    /// 오브젝트 구조: [루트(스크립트, 콜라이더)] / Visual / Placeholder(기본 도형) + CustomModel(넣은 모델).
    /// Apply는 몇 번 불러도 같은 결과가 나온다(이전 CustomModel은 지우고 다시 만든다).
    /// </summary>
    /// <summary>맵 스킨 하나: 길, 잔디, 길가 배경(헛간, 나무, 상자)의 그림을 바꿔 입힌다. 비운 칸은 기본 그림을 쓴다.</summary>
    [System.Serializable]
    public class MapSkin
    {
        public string name;
        public Sprite ground;
        public Sprite grassA;
        public Sprite grassB;
        public Sprite roadEdge;
        public Texture2D barn;
        public Texture2D tree;
        public Texture2D box;
        [Tooltip("이 스킨에서 프랍을 아예 다른 모델로 바꿀 때 (바닥 가운데가 원점, 크기가 맞춰진 프리팹). 비우면 기본 모델에 위 그림만 입힌다")]
        public GameObject barnModel;
        public GameObject treeModel;
        public GameObject boxModel;
    }

    public static class HonkArt
    {
        public const string VisualName = "Visual";
        public const string PlaceholderName = "Placeholder";
        public const string CustomName = "CustomModel";

        public static Transform FindVisual(Transform root)
        {
            if (!root) return null;
            var v = root.Find(VisualName);
            return v ? v : root;
        }

        public static Transform FindCustom(Transform root)
        {
            var v = FindVisual(root);
            return v ? v.Find(CustomName) : null;
        }

        public static void Apply(Transform root, ModelSlot slot)
        {
            if (!root) return;
            var visual = FindVisual(root);

            var old = visual.Find(CustomName);
            if (old)
            {
                old.name = CustomName + " (old)";
                old.gameObject.SetActive(false);
                DestroySafe(old.gameObject);
            }

            bool has = slot != null && slot.HasModel;
            var placeholder = visual.Find(PlaceholderName);
            if (placeholder) placeholder.gameObject.SetActive(!has);
            if (!has) return;

            var inst = Spawn(slot.prefab, visual);
            inst.name = CustomName;
            var t = inst.transform;
            t.localPosition = slot.positionOffset;
            t.localRotation = Quaternion.Euler(slot.rotationOffset);
            t.localScale = slot.prefab.transform.localScale * slot.scale;
            inst.SetActive(true);

            // 판정은 루트의 콜라이더가 담당하므로, 모델 안의 물리는 끈다
            foreach (var c in inst.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var rb in inst.GetComponentsInChildren<Rigidbody>(true))
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            if (slot.overrideCollider)
            {
                var box = root.GetComponent<BoxCollider>();
                if (box)
                {
                    box.size = slot.colliderSize;
                    box.center = new Vector3(0f, slot.colliderSize.y * 0.5f, 0f);
                }
            }
        }

        static GameObject Spawn(GameObject prefab, Transform parent)
        {
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                var linked = PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject;
                if (linked) return linked;
            }
#endif
            return UnityEngine.Object.Instantiate(prefab, parent, false);
        }

        static void DestroySafe(GameObject go)
        {
            if (Application.isPlaying) UnityEngine.Object.Destroy(go);
            else UnityEngine.Object.DestroyImmediate(go);
        }
    }

    /// <summary>넣은 모델에 Animator가 있으면 파라미터를 안전하게 설정한다(없는 이름, 다른 타입은 무시).</summary>
    public class AnimatorLink
    {
        Animator animator;
        readonly Dictionary<int, AnimatorControllerParameterType> parameters = new Dictionary<int, AnimatorControllerParameterType>();

        public bool Active => animator && animator.runtimeAnimatorController && animator.isActiveAndEnabled;

        public void Bind(Transform root)
        {
            parameters.Clear();
            var custom = HonkArt.FindCustom(root);
            animator = custom ? custom.GetComponentInChildren<Animator>(true) : null;
            if (!Active) return;
            foreach (var p in animator.parameters) parameters[p.nameHash] = p.type;
        }

        bool Has(string name, AnimatorControllerParameterType type, out int hash)
        {
            hash = 0;
            if (!Active || string.IsNullOrEmpty(name)) return false;
            hash = Animator.StringToHash(name);
            return parameters.TryGetValue(hash, out var t) && t == type;
        }

        /// <summary>컨트롤러에 이 이름의 Bool 파라미터가 있는지 (없으면 코드 연출로 대신한다)</summary>
        public bool HasBool(string name) => Has(name, AnimatorControllerParameterType.Bool, out _);

        public void Float(string name, float value)
        {
            if (Has(name, AnimatorControllerParameterType.Float, out int h)) animator.SetFloat(h, value);
        }

        public void Bool(string name, bool value)
        {
            if (Has(name, AnimatorControllerParameterType.Bool, out int h)) animator.SetBool(h, value);
        }

        public void Trigger(string name)
        {
            if (Has(name, AnimatorControllerParameterType.Trigger, out int h)) animator.SetTrigger(h);
        }
    }
}

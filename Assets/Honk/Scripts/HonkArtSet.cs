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

        [Header("메인 화면")]
        [Tooltip("메인 화면 배경 (세로 9:16)")]
        public Sprite menuBackground;
        [Tooltip("시작 연출에서 왼쪽에서 걸어 나와 로고 위에서 꽥 하는 거위")]
        public Sprite introGoose;
        [Tooltip("꽥! 효과선")]
        public Sprite honkBurst;
        [Tooltip("메인 화면에서 달리는 농부")]
        public Sprite menuFarmer;
        [Tooltip("메인 화면에서 도망치는 거위")]
        public Sprite menuGoose;
        [Tooltip("큰 시작 버튼 (노란 버튼)")]
        public Sprite playButton;
        [Tooltip("나가기 버튼")]
        public Sprite exitIcon;

        [Header("시작 만화 (시작 버튼을 누르면 클릭할 때마다 한 컷씩. 비우면 만화 없이 바로 시작)")]
        public Sprite comicPanel1;
        public Sprite comicPanel2;
        public Sprite comicPanel3;

        [Header("결과 화면")]
        [Tooltip("거위를 놓쳤을 때 결과 화면에 가득 띄우는 그림 (세로 9:16). 비우면 기본 아이콘")]
        public Sprite escapedPicture;

        [Header("소리")]
        [Tooltip("배경음악 (반복 재생)")]
        public AudioClip music;
        [Tooltip("시작 연출에서 거위가 꽥 하는 소리")]
        public AudioClip honkSound;

        [Header("UI 기타")]
        [Tooltip("시작 화면 로고 이미지. 비우면 HONK! 글자")]
        public Sprite logo;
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

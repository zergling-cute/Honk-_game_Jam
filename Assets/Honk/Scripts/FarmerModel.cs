using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 농부 리깅 모델(Resources/Farmer)을 씬의 농부에 붙인다.
    /// 달리기 애니메이션은 제자리에서 재생한다.
    /// </summary>
    public class FarmerModel : MonoBehaviour
    {
        const float Scale = 2.9f; // 원본 높이 약 0.8 → 기존 도형 농부와 비슷한 2.35

        Animation animationPlayer;
        AnimationState run;
        Transform hips;
        Vector3 hipsRest;

        /// <summary>모델을 불러오지 못하면 경고를 남기고 null을 돌려준다.</summary>
        public static FarmerModel Attach(Transform visual)
        {
            var source = Resources.Load<GameObject>("Farmer/FarmerModel");
            var skin = Resources.Load<Material>("Farmer/FarmerSkin");
            if (!source || !skin)
            {
                Debug.LogWarning("농부 모델을 불러오지 못했습니다: Resources/Farmer");
                return null;
            }

            var instance = Instantiate(source, visual, false);
            instance.name = "Model";
            foreach (var mesh in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                mesh.sharedMaterial = skin;
                mesh.updateWhenOffscreen = true;
            }
            var model = instance.AddComponent<FarmerModel>();
            model.Bind();
            return model;
        }

        void Bind()
        {
            animationPlayer = GetComponent<Animation>();
            // 화면 판정에 상관없이 계속 달리게 한다.
            if (animationPlayer) animationPlayer.cullingType = AnimationCullingType.AlwaysAnimate;
            if (animationPlayer && animationPlayer.clip)
            {
                run = animationPlayer[animationPlayer.clip.name];
                run.wrapMode = WrapMode.Loop;
                animationPlayer.Play(run.name);
                animationPlayer.Sample();
            }

            foreach (var mesh in GetComponentsInChildren<SkinnedMeshRenderer>())
                foreach (var bone in mesh.bones)
                    if (bone.name.EndsWith(":Hips")) hips = bone;
            transform.localScale *= Scale;
            // 원점이 발바닥보다 조금 위라, 신발이 땅에 묻히지 않게 올린다.
            transform.localPosition = Vector3.up * 0.14f;
            if (hips) hipsRest = transform.InverseTransformPoint(hips.position);
        }

        /// <summary>0이면 멈추고, 1이면 평소 달리기 속도.</summary>
        public void SetRunSpeed(float speed)
        {
            if (run != null) run.speed = speed;
        }

        // 원본 애니메이션의 전진 이동은 빼고 위아래 움직임만 남긴다.
        void LateUpdate()
        {
            if (!hips) return;
            if (run != null) animationPlayer.Sample();
            var p = transform.InverseTransformPoint(hips.position);
            p.x = hipsRest.x;
            p.z = hipsRest.z;
            hips.position = transform.TransformPoint(p);
        }
    }
}
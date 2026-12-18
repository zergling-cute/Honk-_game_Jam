using UnityEngine;

namespace Honk
{
    /// <summary>
    /// 거위 리깅 모델(Resources/Goose)을 씬의 거위에 붙인다.
    /// 달리기 애니메이션은 제자리에서 재생하고, 수레를 넘을 때는 날개 뼈를 퍼덕인다.
    /// </summary>
    public class GooseModel : MonoBehaviour
    {
        const float Scale = 6f; // 원본 높이 약 0.34 → 기존 거위 높이 약 2

        Animation animationPlayer;
        AnimationState run;
        Transform hips, leftWing, rightWing;
        Vector3 hipsRest;
        float flapAngle;

        /// <summary>모델을 불러오지 못하면 경고를 남기고 null을 돌려준다.</summary>
        public static GooseModel Attach(Transform visual)
        {
            var source = Resources.Load<GameObject>("Goose/GooseModel");
            var skin = Resources.Load<Material>("Goose/GooseSkin");
            if (!source || !skin)
            {
                Debug.LogWarning("거위 모델을 불러오지 못했습니다: Resources/Goose");
                return null;
            }

            var instance = Instantiate(source, visual, false);
            instance.name = "Model";
            instance.transform.localScale *= Scale;
            // 원본 원점이 몸 뒤쪽이라, 몸통이 거위 위치(그물 중심)에 오도록 당긴다.
            instance.transform.localPosition = Vector3.back * 0.6f;
            foreach (var mesh in instance.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                mesh.sharedMaterial = skin;
                mesh.updateWhenOffscreen = true;
            }
            var model = instance.AddComponent<GooseModel>();
            model.Bind();
            return model;
        }

        void Bind()
        {
            foreach (var bone in GetComponentsInChildren<Transform>())
            {
                if (bone.name.EndsWith(":Hips")) hips = bone;
                else if (bone.name.EndsWith(":LeftArm")) leftWing = bone;
                else if (bone.name.EndsWith(":RightArm")) rightWing = bone;
            }
            animationPlayer = GetComponent<Animation>();
            if (!animationPlayer || !animationPlayer.clip) return;
            run = animationPlayer[animationPlayer.clip.name];
            run.wrapMode = WrapMode.Loop;
            animationPlayer.Play(run.name);
            animationPlayer.Sample();
            if (hips) hipsRest = transform.InverseTransformPoint(hips.position);
        }

        /// <summary>0이면 서 있고, 1이면 평소 달리기 속도.</summary>
        public void SetRunSpeed(float speed)
        {
            if (run != null) run.speed = speed;
        }

        /// <summary>수레를 넘는 진행도(0~1)에 맞춰 세 번 퍼덕인 뒤 접는다.</summary>
        public void Flap(float progress)
        {
            float open = Mathf.SmoothStep(0f, 1f, Mathf.Min(progress, 1f - progress) * 6f);
            flapAngle = (70f - 45f * Mathf.Cos(progress * 6f * Mathf.PI)) * open;
        }

        public float FlapAngle => flapAngle;

        // Animation이 뼈를 갱신한 뒤에 덮어쓴다.
        void LateUpdate()
        {
            // 일시정지 중에도 덮어쓰기가 누적되지 않도록 항상 현재 자세에서 시작한다.
            if (run != null) animationPlayer.Sample();
            if (hips)
            {
                // 원본 애니메이션의 전진 이동은 빼고 위아래 움직임만 남긴다.
                var p = transform.InverseTransformPoint(hips.position);
                p.x = hipsRest.x;
                p.z = hipsRest.z;
                hips.position = transform.TransformPoint(p);
            }
            if (flapAngle == 0f) return;
            if (leftWing) leftWing.rotation = Quaternion.AngleAxis(-flapAngle, transform.forward) * leftWing.rotation;
            if (rightWing) rightWing.rotation = Quaternion.AngleAxis(flapAngle, transform.forward) * rightWing.rotation;
        }
    }
}

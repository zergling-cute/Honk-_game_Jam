using UnityEngine;

namespace Honk
{
    // 맵 스킨, 길 가장자리 둔덕, 길가 소품(헛간, 사과나무, 사과 상자). 팀원 브랜치의 구성을 레인 폭 비율에 맞춰 옮겼다.
    public partial class TrackSpawner
    {
        const float SourceLaneWidth = 2f; // 팀원 빌드의 레인 폭. 가로 위치와 크기를 이 비율로 키운다.

        static readonly float[] SlotScale = { 3.6220474f, 2.3622048f, 0.43307096f }; // 헛간, 나무, 상자
        readonly GameObject[] props = new GameObject[3];
        readonly float[] propScales = new float[3];
        readonly Texture2D[] propSkins = new Texture2D[3];
        Material edgeMaterial;
        bool fields;

        float Ratio => config.laneWidth / SourceLaneWidth;

        /// <summary>고른 맵의 길, 풀밭, 가장자리, 소품, 하늘로 바꾼다. 깔린 길은 ResetTrack에서 새로 만든다.</summary>
        public void ApplyMap()
        {
            if (!groundChunk) return;
            int map = HonkSkins.MapSelected;
            string name = HonkSkins.MapNames[map];
            StyleGround(groundChunk.transform, map == 0 ? null : name);
            ApplyRoadEdge(Resources.Load<Texture2D>("Maps/" + name + "_roadEdge"));

            string[] files = { "Barn", "AppleTree", "AppleBox" };
            for (int i = 0; i < files.Length; i++)
            {
                // 크리스마스 나무와 상자는 모델이 따로 있다. 크기는 프리팹에 맞춰져 있다.
                var own = map == 0 ? null : Resources.Load<GameObject>("Maps/Scenery/" + files[i] + "_" + name + "Scenery");
                props[i] = own ? own : Resources.Load<GameObject>("Maps/Scenery/" + files[i] + "Scenery");
                propScales[i] = own ? 1f : SlotScale[i];
                propSkins[i] = own || map == 0 ? null : Resources.Load<Texture2D>("Maps/Scenery/" + files[i] + "_" + name);
            }
            HonkWeather.Set(map == 2);
            fields = map != 2; // 눈 덮인 맵에는 푸른 밭을 두지 않는다.
        }

        void Decorate(Transform chunk, int index)
        {
            float half = config.chunkLength * 0.5f;
            float fence = config.laneWidth * HonkLanes.Count * 0.5f + 1.2f;
            float k = Ratio;
            foreach (float side in new[] { -1f, 1f })
            {
                bool barn = index % 4 == 2 && (side < 0f) == (index % 8 == 2);
                // 헛간 사이사이에는 작은 집, 나무가 없는 자리에는 양배추 밭.
                bool house = index % 8 == 4 && side > 0f || index % 8 == 0 && side < 0f;
                bool field = fields && index % 4 == 1 && (side < 0f) == (index % 8 == 1);
                if (barn)
                    // 길과 카메라를 비스듬히 바라보게
                    Prop(chunk, 0, new Vector3(side * (fence + 8.3f * k), 0f, Random.Range(-2f, 2f)), 180f - side * 40f, 1f);
                else if (house)
                    PropModels.Attach(chunk, "SmallHouse", 7f, 7f, false, 180f - side * 40f)?.Translate(side * (fence + 6f * k), 0f, 0f, Space.Self);
                else if (field)
                    for (int i = -1; i <= 1; i += 2)
                        PropModels.Attach(chunk, "LettuceField", 7f, 1.2f, false, 90f)?.Translate(side * (fence + 3.5f), 0f, i * 4.5f, Space.Self);
                else
                {
                    int trees = Random.value < 0.5f ? 1 : 2;
                    for (int i = 0; i < trees; i++)
                    {
                        float z = Mathf.Lerp(-half, half, (i + Random.Range(0.2f, 0.8f)) / trees);
                        Prop(chunk, 1, new Vector3(side * (fence + Random.Range(2.5f, 7f) * k), 0f, z),
                            180f + Random.Range(-30f, 30f), Random.Range(0.85f, 1.2f));
                    }
                }
                if (Random.value < 0.45f)
                {
                    float z = Random.Range(-half + 1f, half - 1f);
                    Prop(chunk, 2, new Vector3(side * (fence + 1f * k), 0f, z), 180f + Random.Range(-35f, 35f), 1f);
                    if (Random.value < 0.5f)
                        Prop(chunk, 2, new Vector3(side * (fence + 1.2f * k), 0f, z + 1.25f * k), 180f + Random.Range(-35f, 35f), 0.9f);
                }
            }
        }

        void Prop(Transform parent, int kind, Vector3 position, float yaw, float size)
        {
            if (!props[kind]) return;
            var holder = new GameObject("Scenery").transform;
            holder.SetParent(parent, false);
            holder.localPosition = position;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            holder.localScale = Vector3.one * (size * Ratio);
            var prop = Instantiate(props[kind], holder);
            prop.name = props[kind].name;
            prop.transform.localPosition = Vector3.zero;
            prop.transform.localRotation = Quaternion.identity;
            prop.transform.localScale = props[kind].transform.localScale * propScales[kind];
            foreach (var c in prop.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            if (!propSkins[kind]) return;
            var block = new MaterialPropertyBlock();
            block.SetTexture("_BaseMap", propSkins[kind]);
            block.SetTexture("_MainTex", propSkins[kind]);
            foreach (var r in prop.GetComponentsInChildren<MeshRenderer>(true)) r.SetPropertyBlock(block);
        }

        // 길 양쪽 가장자리에 풀(눈)이 번져 들어온 둔덕을 덮는다. 원본 길 조각에 붙여 두면 복제마다 따라온다.
        void ApplyRoadEdge(Texture2D texture)
        {
            var grass = groundChunk.transform.Find("Grass");
            if (!texture || !grass) return;
            var holder = groundChunk.transform.Find("RoadEdge");
            float k = Ratio;
            if (!holder)
            {
                holder = new GameObject("RoadEdge").transform;
                holder.SetParent(groundChunk.transform, false);
                float pathHalf = config.laneWidth * HonkLanes.Count * 0.5f + 0.3f;
                float inward = 0.9f * k, outward = 0.9f * k, rise = 0.42f * k;
                float flat = inward + outward;
                float width = Mathf.Sqrt(flat * flat + rise * rise);
                float tilt = Mathf.Atan2(rise, flat) * Mathf.Rad2Deg;
                foreach (float side in new[] { -1f, 1f })
                {
                    var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
                    Destroy(quad.GetComponent<Collider>());
                    quad.name = side < 0f ? "EdgeLeft" : "EdgeRight";
                    quad.transform.SetParent(holder, false);
                    quad.transform.localPosition = new Vector3(side * (pathHalf - inward + flat * 0.5f), 0.015f + rise * 0.5f, 0f);
                    // 눕힌 뒤 바깥쪽이 들리게 기울이고, 왼쪽은 좌우를 뒤집는다.
                    quad.transform.localRotation = Quaternion.Euler(0f, 0f, side * tilt) * Quaternion.Euler(90f, 0f, 0f);
                    quad.transform.localScale = new Vector3(side * width, config.chunkLength, 1f);
                    quad.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }

            // 알파 컷 셰이더가 빌드에서 빠지지 않도록 재질 파일을 바탕으로 만든다.
            if (!edgeMaterial) edgeMaterial = new Material(Resources.Load<Material>("Maps/RoadEdge"));
            texture.wrapMode = TextureWrapMode.Repeat;
            edgeMaterial.mainTexture = texture;
            float tile = config.laneWidth * 0.65f * texture.height / texture.width;
            edgeMaterial.mainTextureScale = new Vector2(1f, Mathf.Max(1f, Mathf.Round(config.chunkLength / tile)));
            edgeMaterial.color = Color.white;
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true)) r.sharedMaterial = edgeMaterial;
        }

        /// <summary>옷장의 맵 미리보기용 길 조각. 게임과 같은 방식으로 길, 풀밭, 소품을 놓는다.</summary>
        public GameObject MakePreviewChunk(Transform parent, int index)
        {
            var chunk = Instantiate(groundChunk, parent);
            chunk.SetActive(true);
            chunk.transform.localRotation = Quaternion.identity;
            Dress(chunk.transform, index);
            foreach (var c in chunk.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            return chunk;
        }

        public float ChunkLength => config.chunkLength;
    }
}
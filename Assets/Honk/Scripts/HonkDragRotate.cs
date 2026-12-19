using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Honk
{
    /// <summary>좌우로 끌면 끈 거리(화면 높이 대비 비율)를 알려 준다. 옷장 미리보기 돌려 보기에 쓴다.</summary>
    public class HonkDragRotate : MonoBehaviour, IDragHandler
    {
        public Action<float> Dragged;

        public void OnDrag(PointerEventData eventData)
        {
            if (Screen.height > 0) Dragged?.Invoke(eventData.delta.x / Screen.height);
        }
    }
}

using UnityEngine;
using UnityEngine.UI;

namespace BorderCollieRanch
{
    public abstract class RanchInterior : MonoBehaviour
    {
        internal abstract void Initialize(RanchGame game, Font font);
        internal abstract void ShowMessage(string message);

        RenderTexture target;
        internal RanchStage Stage { get; private set; }

        protected Camera CreateRoom(RectTransform room, Color32 color)
        {
            Stage = new RanchStage("室内模型", transform);
            var camera = RanchStage.Group("室内俯视相机", transform).gameObject.AddComponent<Camera>();
            RanchStage.Aim(camera, new Vector2(8, 5.5f));
            camera.orthographicSize = 5.5f;
            camera.allowHDR = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = color;
            target = new RenderTexture(1536, 1056, 24) { name = "室内画面" };
            camera.targetTexture = target;
            var display = room.gameObject.AddComponent<RawImage>();
            display.texture = target;
            display.raycastTarget = false;
            return camera;
        }

        protected void OnDestroy()
        {
            Stage?.Dispose();
            if (target) Destroy(target);
        }

        protected RectTransform CreateInteriorCanvas(Color32 color)
        {
            Camera camera = new GameObject("室内底色相机", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = color;
            camera.cullingMask = 0;
            camera.allowHDR = camera.allowMSAA = false;

            RectTransform canvas = RanchUi.CreateCanvas(transform);
            RectTransform backdrop = RanchUi.Paint(canvas, "室内底色", RanchUi.Left, Vector2.zero, Vector2.zero, color);
            RanchUi.Stretch(backdrop);
            return canvas;
        }
    }
}

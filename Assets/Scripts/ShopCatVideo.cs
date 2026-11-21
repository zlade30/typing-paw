using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace PawType
{
    /// <summary>
    /// Plays a looping clip with transparency in a UI rect: the shopkeeper cat waving
    /// from the stall's window. The clip is a VP8 WebM carrying its own alpha, which
    /// Unity's VideoPlayer decodes on every platform, played into a transparent render
    /// texture of the clip's size and shown through a RawImage filling this rect.
    ///
    /// The picture stays hidden until the first frame is ready, so the screen never
    /// shows an empty or garbage frame while the clip starts.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class ShopCatVideo : MonoBehaviour
    {
        [SerializeField] VideoClip clip;
        [Tooltip("Speed of the loop. 1 is as recorded.")]
        [SerializeField] float playbackSpeed = 1f;

        RawImage _image;
        VideoPlayer _player;
        RenderTexture _texture;

        void Awake()
        {
            if (clip == null) return;

            int w = Mathf.Max(2, (int)clip.width), h = Mathf.Max(2, (int)clip.height);
            _texture = new RenderTexture(w, h, 0, RenderTextureFormat.ARGB32) { name = "ShopCatVideo" };
            _texture.Create();
            var was = RenderTexture.active;
            RenderTexture.active = _texture;
            GL.Clear(true, true, Color.clear);
            RenderTexture.active = was;

            _image = gameObject.GetComponent<RawImage>();
            if (_image == null) _image = gameObject.AddComponent<RawImage>();
            _image.texture = _texture;
            _image.raycastTarget = false;
            _image.enabled = false;

            _player = gameObject.AddComponent<VideoPlayer>();
            _player.playOnAwake = false;
            _player.source = VideoSource.VideoClip;
            _player.clip = clip;
            _player.isLooping = true;
            _player.renderMode = VideoRenderMode.RenderTexture;
            _player.targetTexture = _texture;
            _player.audioOutputMode = VideoAudioOutputMode.None;
            _player.skipOnDrop = true;
            _player.waitForFirstFrame = true;
            _player.playbackSpeed = playbackSpeed;
            _player.sendFrameReadyEvents = true;
            _player.frameReady += OnFirstFrame;
            _player.prepareCompleted += p => p.Play();
            _player.Prepare();
        }

        void OnFirstFrame(VideoPlayer p, long frame)
        {
            if (_image != null) _image.enabled = true;
            // Only the first is needed; asking for every frame costs a callback each.
            p.frameReady -= OnFirstFrame;
            p.sendFrameReadyEvents = false;
        }

        void OnDestroy()
        {
            if (_player != null) _player.Stop();
            if (_texture != null)
            {
                _texture.Release();
                Destroy(_texture);
            }
        }
    }
}

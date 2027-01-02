using UnityEngine;

namespace Incremental.World
{
    /// <summary>
    /// Real-time audio-amplitude facial lip-sync driven by the active VO AudioSource:
    /// - Rotates the character's rigged `jaw` bone cleanly downward from its rest pose (+X local axis)
    ///   without EVER accumulating rotation across frames when an animation clip doesn't key the jaw bone!
    /// - Layers subtle natural head micro-nods cleanly over both keyed and un-keyed clips.
    /// </summary>
    public sealed class VoiceLipSyncAnimator : MonoBehaviour
    {
        [SerializeField] private float maxJawOpenDeg = 18f;
        [SerializeField] private float sensitivity = 13.5f;
        [SerializeField] private float openSmoothSpeed = 26f;
        [SerializeField] private float closeSmoothSpeed = 18f;

        private Transform _jawBone;
        private Transform _headBone;
        private Quaternion _jawRestLocalRot = Quaternion.identity;
        private Quaternion _headRestLocalRot = Quaternion.identity;
        private Quaternion _lastAppliedHeadLocalRot = Quaternion.identity;
        private bool _hasAppliedHead;
        private bool _bonesSearched;

        private AudioSource _activeVoiceSource;
        private bool _isSpeaking;
        private float _currentOpen01;
        private float _speechPhase;
        private readonly float[] _sampleBuffer = new float[256];

        public void BeginSpeaking(AudioSource voiceSource)
        {
            EnsureBones();
            _activeVoiceSource = voiceSource;
            _isSpeaking = true;
            _speechPhase = Random.Range(0f, 10f);
        }

        public void StopSpeaking()
        {
            _isSpeaking = false;
            _activeVoiceSource = null;
        }

        public Vector3 GetHeadWorldPosition(float fallbackHeight)
        {
            EnsureBones();
            if (_headBone != null)
                return _headBone.position + Vector3.up * 0.05f;
            return transform.position + Vector3.up * fallbackHeight;
        }

        private void EnsureBones()
        {
            if (_bonesSearched) return;
            _bonesSearched = true;
            foreach (var tr in GetComponentsInChildren<Transform>(true))
            {
                if (_jawBone == null && string.Equals(tr.name, "jaw", System.StringComparison.OrdinalIgnoreCase))
                {
                    _jawBone = tr;
                    _jawRestLocalRot = tr.localRotation;
                }
                else if (_headBone == null && string.Equals(tr.name, "head", System.StringComparison.OrdinalIgnoreCase))
                {
                    _headBone = tr;
                    _headRestLocalRot = tr.localRotation;
                }
            }
        }

        private void LateUpdate()
        {
            float targetOpen = 0f;

            if (_isSpeaking)
            {
                if (_activeVoiceSource != null && _activeVoiceSource.isPlaying)
                {
                    _activeVoiceSource.GetOutputData(_sampleBuffer, 0);
                    float sumSq = 0f;
                    for (int i = 0; i < _sampleBuffer.Length; i++)
                        sumSq += _sampleBuffer[i] * _sampleBuffer[i];
                    float rms = Mathf.Sqrt(sumSq / _sampleBuffer.Length);

                    float volNorm = Mathf.Max(0.08f, _activeVoiceSource.volume);
                    float adjustedRms = rms / volNorm;

                    _speechPhase += Time.unscaledDeltaTime * 15f;
                    float cadence = 0.80f + 0.20f * Mathf.Sin(_speechPhase);
                    targetOpen = Mathf.Clamp01((adjustedRms - 0.012f) * sensitivity * cadence);
                }
                else if (_activeVoiceSource == null)
                {
                    _speechPhase += Time.unscaledDeltaTime * 13.5f;
                    targetOpen = Mathf.Clamp01((Mathf.Sin(_speechPhase) * 0.5f + 0.5f) * 0.55f);
                }
                else
                {
                    _isSpeaking = false;
                    _activeVoiceSource = null;
                }
            }

            float dt = Time.unscaledDeltaTime;
            float speed = targetOpen > _currentOpen01 ? openSmoothSpeed : closeSmoothSpeed;
            _currentOpen01 = Mathf.MoveTowards(_currentOpen01, targetOpen, dt * speed * 0.14f);

            EnsureBones();

            // Always assign ABSOLUTELY from _jawRestLocalRot so jaw opens cleanly with zero spinning or head twitch!
            if (_jawBone != null)
            {
                float angle = _currentOpen01 * maxJawOpenDeg;
                _jawBone.localRotation = _jawRestLocalRot * Quaternion.Euler(angle, 0f, 0f);
            }
        }
    }
}

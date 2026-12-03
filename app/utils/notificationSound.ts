let sharedAudioCtx: AudioContext | null = null;

/**
 * Plays a gentle two-tone chime when an in-app notification arrives.
 */
export function playNotificationChime() {
  if (!import.meta.client) return;
  try {
    const AudioCtx =
      window.AudioContext ||
      (window as unknown as { webkitAudioContext?: typeof AudioContext })
        .webkitAudioContext;
    if (!AudioCtx) return;

    sharedAudioCtx ??= new AudioCtx();
    if (sharedAudioCtx.state === 'suspended') {
      void sharedAudioCtx.resume();
    }

    const now = sharedAudioCtx.currentTime;
    const notes = [880, 1174.66]; // A5 -> D6

    notes.forEach((freq, idx) => {
      const osc = sharedAudioCtx!.createOscillator();
      const gain = sharedAudioCtx!.createGain();
      const start = now + idx * 0.11;

      osc.type = 'sine';
      osc.frequency.setValueAtTime(freq, start);

      gain.gain.setValueAtTime(0.001, start);
      gain.gain.exponentialRampToValueAtTime(0.12, start + 0.02);
      gain.gain.exponentialRampToValueAtTime(0.001, start + 0.22);

      osc.connect(gain);
      gain.connect(sharedAudioCtx!.destination);

      osc.start(start);
      osc.stop(start + 0.24);
    });
  } catch {
    // Ignore audio context restrictions prior to user gesture.
  }
}

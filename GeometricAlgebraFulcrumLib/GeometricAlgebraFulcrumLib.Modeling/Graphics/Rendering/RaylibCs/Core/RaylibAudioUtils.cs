using System.Text;
using Raylib_cs;

namespace GeometricAlgebraFulcrumLib.Modeling.Graphics.Rendering.RaylibCs.Core
{
    /// <summary>
    /// Safe C# wrapper for raylib audio device, wave, sound, music, and audio stream functions.
    /// All methods map directly to the underlying Raylib API, using standard C# types
    /// (string, bool, float, byte[], etc.) and providing safe overloads where possible.
    /// </summary>
    public static class RaylibAudioUtils
    {
        // ========================================================================
        // Audio Device Management
        // ========================================================================

        /// <summary>
        /// Initialize audio device and context.
        /// </summary>
        public static void InitAudioDevice()
        {
            Raylib.InitAudioDevice();
        }

        /// <summary>
        /// Close the audio device and context.
        /// </summary>
        public static void CloseAudioDevice()
        {
            Raylib.CloseAudioDevice();
        }

        /// <summary>
        /// Check if audio device has been initialized successfully.
        /// </summary>
        public static bool IsAudioDeviceReady()
        {
            return Raylib.IsAudioDeviceReady();
        }

        /// <summary>
        /// Set master volume (listener).
        /// </summary>
        /// <param name="volume">Volume level (0.0 to 1.0).</param>
        public static void SetMasterVolume(float volume)
        {
            Raylib.SetMasterVolume(volume);
        }

        /// <summary>
        /// Get master volume (listener).
        /// </summary>
        public static float GetMasterVolume()
        {
            return Raylib.GetMasterVolume();
        }

        // ========================================================================
        // Wave Loading / Unloading
        // ========================================================================

        /// <summary>
        /// Load wave data from a file.
        /// </summary>
        public static Wave LoadWaveFromFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return new Wave();
            byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
            
            unsafe 
            {
                fixed (byte* ptr = bytes)
                {
                    return Raylib.LoadWave((sbyte*)ptr);
                }
            }
        }

        /// <summary>
        /// Load wave from memory buffer.
        /// </summary>
        /// <param name="fileType">File extension, e.g., ".wav".</param>
        /// <param name="data">Byte array containing the audio data.</param>
        /// <returns>Loaded Wave structure.</returns>
        public static Wave LoadWaveFromMemory(string fileType, byte[] data)
        {
            if (string.IsNullOrEmpty(fileType) || data.Length == 0)
                return new Wave();
            byte[] typeBytes = Encoding.UTF8.GetBytes(fileType + "\0");
            
            unsafe
            {
                fixed (byte* typePtr = typeBytes)
                fixed (byte* dataPtr = data)
                {
                    return Raylib.LoadWaveFromMemory((sbyte*)typePtr, dataPtr, data.Length);
                }
            }
        }

        /// <summary>
        /// Checks if wave data is valid (data loaded and parameters).
        /// </summary>
        public static bool IsValid(this Wave wave)
        {
            return Raylib.IsWaveValid(wave);
        }

        /// <summary>
        /// Unload wave data.
        /// </summary>
        public static void Unload(this Wave wave)
        {
            Raylib.UnloadWave(wave);
        }

        /// <summary>
        /// Export wave data to a file. Returns true on success.
        /// </summary>
        public static bool ExportToFile(this Wave wave, string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
            
            unsafe
            {
                fixed (byte* ptr = bytes)
                {
                    return Raylib.ExportWave(wave, (sbyte*)ptr);
                }
            }
        }

        /// <summary>
        /// Export wave sample data to a code file (.h). Returns true on success.
        /// </summary>
        public static bool ExportToCodeFile(this Wave wave, string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return false;
            byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
            
            unsafe
            {
                fixed (byte* ptr = bytes)
                {
                    return Raylib.ExportWaveAsCode(wave, (sbyte*)ptr);
                }
            }
        }

        // ========================================================================
        // Sound Loading / Unloading
        // ========================================================================

        /// <summary>
        /// Load sound from a file.
        /// </summary>
        public static Sound LoadSoundFromFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return new Sound();
            byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
            
            unsafe
            {
                fixed (byte* ptr = bytes)
                {
                    return Raylib.LoadSound((sbyte*)ptr);
                }
            }
        }

        /// <summary>
        /// Load sound from wave data.
        /// </summary>
        public static Sound LoadSoundFromWave(Wave wave)
        {
            return Raylib.LoadSoundFromWave(wave);
        }

        /// <summary>
        /// Create a new sound that shares the same sample data as the source sound.
        /// Does not own the sound data (alias).
        /// </summary>
        public static Sound LoadAlias(this Sound source)
        {
            return Raylib.LoadSoundAlias(source);
        }

        /// <summary>
        /// Checks if a sound is valid (data loaded and buffers initialized).
        /// </summary>
        public static bool IsValid(this Sound sound)
        {
            return Raylib.IsSoundValid(sound);
        }

        /// <summary>
        /// Unload a sound (frees GPU memory).
        /// </summary>
        public static void Unload(this Sound sound)
        {
            Raylib.UnloadSound(sound);
        }

        /// <summary>
        /// Unload a sound alias (does not deallocate sample data).
        /// </summary>
        public static Sound UnloadAlias(this Sound alias)
        {
            Raylib.UnloadSoundAlias(alias);
            return alias;
        }

        /// <summary>
        /// Update sound buffer with new data.
        /// </summary>
        /// <param name="sound">Sound to update.</param>
        /// <param name="data">Byte array containing PCM data.</param>
        /// <param name="sampleCount">Number of samples to upload.</param>
        public static Sound Update(this Sound sound, byte[] data, int sampleCount)
        {
            if (data.Length == 0) return sound;
            
            unsafe
            {
                fixed (byte* ptr = data)
                {
                    Raylib.UpdateSound(sound, ptr, sampleCount);
                }
            }
            return sound;
        }

        /// <summary>
        /// Update sound buffer with new data (Span overload).
        /// </summary>
        public static Sound Update(this Sound sound, Span<byte> data, int sampleCount)
        {
            if (data.IsEmpty) return sound;
            
            unsafe
            {
                fixed (byte* ptr = data)
                {
                    Raylib.UpdateSound(sound, ptr, sampleCount);
                }
            }
            return sound;
        }

        // ========================================================================
        // Sound Playback Control
        // ========================================================================

        /// <summary>
        /// Play a sound.
        /// </summary>
        public static Sound Play(this Sound sound)
        {
            Raylib.PlaySound(sound);
            return sound;
        }

        /// <summary>
        /// Stop playing a sound.
        /// </summary>
        public static Sound Stop(this Sound sound)
        {
            Raylib.StopSound(sound);
            return sound;
        }

        /// <summary>
        /// Pause a sound.
        /// </summary>
        public static Sound Pause(this Sound sound)
        {
            Raylib.PauseSound(sound);
            return sound;
        }

        /// <summary>
        /// Resume a paused sound.
        /// </summary>
        public static Sound Resume(this Sound sound)
        {
            Raylib.ResumeSound(sound);
            return sound;
        }

        /// <summary>
        /// Check if a sound is currently playing.
        /// </summary>
        public static bool IsPlaying(this Sound sound)
        {
            return Raylib.IsSoundPlaying(sound);
        }

        /// <summary>
        /// Set volume for a sound (1.0 is max level).
        /// </summary>
        public static Sound SetVolume(this Sound sound, float volume)
        {
            Raylib.SetSoundVolume(sound, volume);
            return sound;
        }

        /// <summary>
        /// Set pitch for a sound (1.0 is base level).
        /// </summary>
        public static Sound SetPitch(this Sound sound, float pitch)
        {
            Raylib.SetSoundPitch(sound, pitch);
            return sound;
        }

        /// <summary>
        /// Set pan for a sound (-1.0 left, 0.0 center, 1.0 right).
        /// </summary>
        public static Sound SetPan(this Sound sound, float pan)
        {
            Raylib.SetSoundPan(sound, pan);
            return sound;
        }

        // ========================================================================
        // Wave Manipulation
        // ========================================================================

        /// <summary>
        /// Copy a wave to a new wave.
        /// </summary>
        public static Wave GetCopy(this Wave wave)
        {
            return Raylib.WaveCopy(wave);
        }

        /// <summary>
        /// Crop a wave to defined frames range.
        /// </summary>
        public static Wave Crop(this ref Wave wave, int initFrame, int finalFrame)
        {
            unsafe
            {
                fixed (Wave* ptr = &wave)
                {
                    Raylib.WaveCrop(ptr, initFrame, finalFrame);
                }
            }
            return wave;
        }

        /// <summary>
        /// Convert wave data to desired format.
        /// </summary>
        public static Wave SetFormat(this ref Wave wave, int sampleRate, int sampleSize, int channels)
        {
            unsafe
            {
                fixed (Wave* ptr = &wave)
                {
                    Raylib.WaveFormat(ptr, sampleRate, sampleSize, channels);
                }
            }
            return wave;
        }

        /// <summary>
        /// Get samples data from wave as a float array.
        /// The unmanaged memory is automatically freed after copying.
        /// </summary>
        public static float[] LoadSamples(this Wave wave)
        {
            unsafe
            {
                float* samples = Raylib.LoadWaveSamples(wave);
                if (samples == null) return [];

                var count = wave.FrameCount;
                float[] result = new float[count];
                for (int i = 0; i < count; i++)
                    result[i] = samples[i];

                Raylib.UnloadWaveSamples(samples);
                return result;
            }
        }

        /// <summary>
        /// Unload samples data loaded with LoadWaveSamples (raw pointer version).
        /// </summary>
        public static void UnloadWaveSamples(IntPtr samples)
        {
            unsafe
            {
                Raylib.UnloadWaveSamples((float*)samples);
            }
        }

        // ========================================================================
        // Music Management
        // ========================================================================

        /// <summary>
        /// Load music stream from a file.
        /// </summary>
        public static Music LoadMusicStreamFromFile(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return new Music();
            byte[] bytes = Encoding.UTF8.GetBytes(fileName + "\0");
            
            unsafe
            {
                fixed (byte* ptr = bytes)
                {
                    return Raylib.LoadMusicStream((sbyte*)ptr);
                }
            }
        }

        /// <summary>
        /// Load music stream from memory buffer.
        /// </summary>
        public static Music LoadMusicStreamFromMemory(string fileType, byte[] data)
        {
            if (string.IsNullOrEmpty(fileType) || data.Length == 0)
                return new Music();
            
            byte[] typeBytes = Encoding.UTF8.GetBytes(fileType + "\0");
            
            unsafe
            {
                fixed (byte* typePtr = typeBytes)
                fixed (byte* dataPtr = data)
                {
                    return Raylib.LoadMusicStreamFromMemory((sbyte*)typePtr, dataPtr, data.Length);
                }
            }
        }

        /// <summary>
        /// Checks if a music stream is valid (context and buffers initialized).
        /// </summary>
        public static bool IsValid(this Music music)
        {
            return Raylib.IsMusicValid(music);
        }

        /// <summary>
        /// Unload music stream.
        /// </summary>
        public static void Unload(this Music music)
        {
            Raylib.UnloadMusicStream(music);
        }

        /// <summary>
        /// Start music playing.
        /// </summary>
        public static Music Play(this Music music)
        {
            Raylib.PlayMusicStream(music);
            return music;
        }

        /// <summary>
        /// Check if music is playing.
        /// </summary>
        public static bool IsPlaying(this Music music)
        {
            return Raylib.IsMusicStreamPlaying(music);
        }

        /// <summary>
        /// Updates buffers for music streaming (call this regularly).
        /// </summary>
        public static Music Update(this Music music)
        {
            Raylib.UpdateMusicStream(music);
            return music;
        }

        /// <summary>
        /// Stop music playing.
        /// </summary>
        public static Music Stop(this Music music)
        {
            Raylib.StopMusicStream(music);
            return music;
        }

        /// <summary>
        /// Pause music playing.
        /// </summary>
        public static Music Pause(this Music music)
        {
            Raylib.PauseMusicStream(music);
            return music;
        }

        /// <summary>
        /// Resume playing paused music.
        /// </summary>
        public static Music Resume(this Music music)
        {
            Raylib.ResumeMusicStream(music);
            return music;
        }

        /// <summary>
        /// Seek music to a position (in seconds).
        /// </summary>
        public static Music Seek(this Music music, float position)
        {
            Raylib.SeekMusicStream(music, position);
            return music;
        }

        /// <summary>
        /// Set volume for music (1.0 is max level).
        /// </summary>
        public static Music SetVolume(this Music music, float volume)
        {
            Raylib.SetMusicVolume(music, volume);
            return music;
        }

        /// <summary>
        /// Set pitch for a music (1.0 is base level).
        /// </summary>
        public static Music SetPitch(this Music music, float pitch)
        {
            Raylib.SetMusicPitch(music, pitch);
            return music;
        }

        /// <summary>
        /// Set pan for a music (-1.0 left, 0.0 center, 1.0 right).
        /// </summary>
        public static Music SetPan(this Music music, float pan)
        {
            Raylib.SetMusicPan(music, pan);
            return music;
        }

        /// <summary>
        /// Get music time length (in seconds).
        /// </summary>
        public static float GetTimeLength(this Music music)
        {
            return Raylib.GetMusicTimeLength(music);
        }

        /// <summary>
        /// Get current music time played (in seconds).
        /// </summary>
        public static float GetTimePlayed(this Music music)
        {
            return Raylib.GetMusicTimePlayed(music);
        }

        // ========================================================================
        // AudioStream Management
        // ========================================================================

        /// <summary>
        /// Init audio stream (to stream raw audio PCM data).
        /// </summary>
        public static AudioStream InitAudioStream(uint sampleRate, uint sampleSize, uint channels)
        {
            return Raylib.LoadAudioStream(sampleRate, sampleSize, channels);
        }

        /// <summary>
        /// Checks if an audio stream is valid (buffers initialized).
        /// </summary>
        public static bool IsValid(this AudioStream stream)
        {
            return Raylib.IsAudioStreamValid(stream);
        }

        /// <summary>
        /// Unload audio stream and free memory.
        /// </summary>
        public static void Unload(this AudioStream stream)
        {
            Raylib.UnloadAudioStream(stream);
        }

        /// <summary>
        /// Update audio stream buffers with data (byte array).
        /// </summary>
        public static AudioStream Update(this AudioStream stream, byte[] data, int frameCount)
        {
            if (data.Length == 0) return stream;
            
            unsafe
            {
                fixed (byte* ptr = data)
                {
                    Raylib.UpdateAudioStream(stream, ptr, frameCount);
                }
            }
            return stream;
        }

        /// <summary>
        /// Update audio stream buffers with data (Span).
        /// </summary>
        public static AudioStream Update(this AudioStream stream, Span<byte> data, int frameCount)
        {
            if (data.IsEmpty) return stream;
            
            unsafe
            {
                fixed (byte* ptr = data)
                {
                    Raylib.UpdateAudioStream(stream, ptr, frameCount);
                }
            }
            return stream;
        }

        /// <summary>
        /// Check if any audio stream buffers requires refill.
        /// </summary>
        public static bool IsProcessed(this AudioStream stream)
        {
            return Raylib.IsAudioStreamProcessed(stream);
        }

        /// <summary>
        /// Play audio stream.
        /// </summary>
        public static AudioStream Play(this AudioStream stream)
        {
            Raylib.PlayAudioStream(stream);
            return stream;
        }

        /// <summary>
        /// Pause audio stream.
        /// </summary>
        public static AudioStream Pause(this AudioStream stream)
        {
            Raylib.PauseAudioStream(stream);
            return stream;
        }

        /// <summary>
        /// Resume audio stream.
        /// </summary>
        public static AudioStream Resume(this AudioStream stream)
        {
            Raylib.ResumeAudioStream(stream);
            return stream;
        }

        /// <summary>
        /// Check if audio stream is playing.
        /// </summary>
        public static bool IsPlaying(this AudioStream stream)
        {
            return Raylib.IsAudioStreamPlaying(stream);
        }

        /// <summary>
        /// Stop audio stream.
        /// </summary>
        public static AudioStream Stop(this AudioStream stream)
        {
            Raylib.StopAudioStream(stream);
            return stream;
        }

        /// <summary>
        /// Set volume for audio stream (1.0 is max level).
        /// </summary>
        public static AudioStream SetVolume(this AudioStream stream, float volume)
        {
            Raylib.SetAudioStreamVolume(stream, volume);
            return stream;
        }

        /// <summary>
        /// Set pitch for audio stream (1.0 is base level).
        /// </summary>
        public static AudioStream SetPitch(this AudioStream stream, float pitch)
        {
            Raylib.SetAudioStreamPitch(stream, pitch);
            return stream;
        }

        /// <summary>
        /// Set pan for audio stream (-1.0 to 1.0 range, 0.0 is centered).
        /// </summary>
        public static AudioStream SetPan(this AudioStream stream, float pan)
        {
            Raylib.SetAudioStreamPan(stream, pan);
            return stream;
        }

        /// <summary>
        /// Default size for new audio streams.
        /// </summary>
        public static void SetAudioStreamBufferSizeDefault(int size)
        {
            Raylib.SetAudioStreamBufferSizeDefault(size);
        }

        // // ========================================================================
        // // Advanced: Audio Callbacks and Processors (Raw Pointers)
        // // ========================================================================
        //
        // /// <summary>
        // /// Audio thread callback to request new data.
        // /// This is an advanced feature; the callback must be a function pointer with Cdecl calling convention.
        // /// The user is responsible for keeping the delegate alive.
        // /// Example: use <see cref="Marshal.GetFunctionPointerForDelegate"/> and cast to the appropriate delegate type.
        // /// </summary>
        // public static unsafe AudioStream SetCallback(this AudioStream stream, delegate* unmanaged[Cdecl]<void*, uint, void> callback)
        // {
        //     Raylib.SetAudioStreamCallback(stream, callback);
        //     return stream;
        // }
        //
        // /// <summary>
        // /// Attach audio stream processor to stream, receives frames x 2 samples as 'float' (stereo).
        // /// Advanced: function pointer with Cdecl.
        // /// </summary>
        // public static unsafe AudioStream AttachProcessor(this AudioStream stream, delegate* unmanaged[Cdecl]<void*, uint, void> processor)
        // {
        //     Raylib.AttachAudioStreamProcessor(stream, processor);
        //     return stream;
        // }
        //
        // /// <summary>
        // /// Detach audio stream processor from stream.
        // /// </summary>
        // public static unsafe AudioStream DetachProcessor(this AudioStream stream, delegate* unmanaged[Cdecl]<void*, uint, void> processor)
        // {
        //     Raylib.DetachAudioStreamProcessor(stream, processor);
        //     return stream;
        // }
        //
        // /// <summary>
        // /// Attach audio stream processor to the entire audio pipeline, receives frames x 2 samples as 'float' (stereo).
        // /// Advanced: function pointer with Cdecl.
        // /// </summary>
        // public static unsafe void AttachAudioMixedProcessor(delegate* unmanaged[Cdecl]<void*, uint, void> processor)
        // {
        //     Raylib.AttachAudioMixedProcessor(processor);
        // }
        //
        // /// <summary>
        // /// Detach audio stream processor from the entire audio pipeline.
        // /// </summary>
        // public static unsafe void DetachAudioMixedProcessor(delegate* unmanaged[Cdecl]<void*, uint, void> processor)
        // {
        //     Raylib.DetachAudioMixedProcessor(processor);
        // }
    }
}
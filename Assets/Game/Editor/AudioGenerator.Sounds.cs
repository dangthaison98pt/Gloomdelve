using System;
using UnityEngine;

namespace Gloomdelve.EditorTools
{
    /// <summary>
    /// The sounds of every thing that had none, or borrowed another's (a croak for a mummy, a shop jingle for a heart):
    /// each its own file under Audio/Sfx. As with the rest, a file that is there already is kept.
    /// </summary>
    public static partial class AudioGenerator
    {
        /// <summary>A tone that swells in and out (sine envelope) instead of striking and falling.</summary>
        static void Swell(float[] b, float start, float dur, float f0, float f1, Osc osc, float vol, float vibrato = 0f, float vibHz = 6f)
        {
            int s0 = (int)(start * SR), n = (int)(dur * SR);
            float ph = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)n;
                float f = f0 * Mathf.Pow(f1 / f0, t);
                if (vibrato > 0f) f *= 1f + vibrato * Mathf.Sin(i / (float)SR * vibHz * Mathf.PI * 2f);
                ph += f / SR;
                b[s0 + i] += osc(ph) * vol * Mathf.Sin(t * Mathf.PI);
            }
        }

        /// <summary>Filtered noise that swells in and out (a breath, a wind, a hiss of steam).</summary>
        static void Breath(float[] b, float start, float dur, float vol, float cut0, float cut1)
        {
            int s0 = (int)(start * SR), n = (int)(dur * SR);
            float y = 0f;
            for (int i = 0; i < n && s0 + i < b.Length; i++)
            {
                float t = i / (float)n;
                y += (Noise() - y) * Mathf.Lerp(cut0, cut1, t);
                b[s0 + i] += y * vol * Mathf.Sin(t * Mathf.PI);
            }
        }

        /// <summary>A growl: a low saw with a rough, fast wobble and a breath under it (a voice, not a tone).</summary>
        static void Growl(float[] b, float start, float dur, float f0, float f1, float vol, float rough = 0.12f, float roughHz = 28f)
        {
            Swell(b, start, dur, f0, f1, p => Saw(p) * 0.7f + Sq(p, 0.3f) * 0.3f, vol, rough, roughHz);
            Swell(b, start, dur, f0 * 1.5f, f1 * 1.5f, Saw, vol * 0.3f, rough * 1.3f, roughHz * 1.1f);
            Breath(b, start, dur, vol * 0.5f, 0.15f, 0.08f);
        }

        static float Bell(float p) => Sin(p) * 0.7f + Sin(p * 2.76f) * 0.2f + Sin(p * 5.4f) * 0.1f;
        static float Reed(float p) => Sq(p, 0.3f) * 0.5f + Tri(p) * 0.5f;

        static void MoreSounds()
        {
            // ------------------------------------------------------------------ the player
            Sfx("dash", 0.22f, b => { Breath(b, 0, 0.2f, 0.9f, 0.1f, 0.6f); NoiseBurst(b, 0, 0.03f, 0.5f, 0.9f, 0.7f); }, 0.6f);
            Sfx("step", 0.06f, b => { NoiseBurst(b, 0, 0.05f, 0.7f, 0.35f, 0.15f, 2f); Tone(b, 0, 0.04f, 160, 110, Sin, 0.4f); }, 0.35f);
            Sfx("ladder_grab", 0.09f, b => { NoiseBurst(b, 0, 0.04f, 0.6f, 0.5f, 0.3f); Tone(b, 0, 0.07f, 300, 240, Tri, 0.4f); }, 0.45f);
            Sfx("ladder_step", 0.07f, b => { Tone(b, 0, 0.06f, 260, 200, Tri, 0.4f); NoiseBurst(b, 0, 0.03f, 0.3f, 0.4f, 0.2f); }, 0.3f);
            Sfx("swim_stroke", 0.35f, b => { Breath(b, 0, 0.32f, 0.7f, 0.25f, 0.06f); Tone(b, 0.02f, 0.12f, 380, 220, Sin, 0.2f); }, 0.45f);
            Sfx("water_exit", 0.4f, b => { NoiseBurst(b, 0, 0.18f, 0.6f, 0.45f, 0.1f); for (int i = 0; i < 3; i++) Tone(b, 0.12f + i * 0.08f, 0.05f, 900 - i * 120, 500, Sin, 0.25f); }, 0.5f);
            Sfx("glider_open", 0.25f, b => { NoiseBurst(b, 0, 0.05f, 0.9f, 0.8f, 0.5f); Breath(b, 0.03f, 0.2f, 0.5f, 0.2f, 0.1f); }, 0.55f);
            Sfx("fizzle", 0.4f, b => { NoiseBurst(b, 0, 0.4f, 0.6f, 0.9f, 0.6f, 1.2f); Tone(b, 0, 0.15f, 1200, 1500, Sin, 0.15f); }, 0.5f);
            Sfx("metal_clank", 0.35f, b => { Tone(b, 0, 0.3f, 880, 870, Bell, 0.5f); Tone(b, 0, 0.2f, 1630, 1620, Sin, 0.25f); NoiseBurst(b, 0, 0.02f, 0.6f, 0.9f, 0.8f); }, 0.55f);
            Sfx("dizzy", 0.7f, b => { Swell(b, 0, 0.7f, 900, 450, Tri, 0.5f, 0.08f, 9f); Swell(b, 0.05f, 0.6f, 1200, 600, Sin, 0.25f, 0.1f, 7f); }, 0.5f);
            Sfx("sticky", 0.4f, b => { Swell(b, 0, 0.35f, 140, 90, p => Saw(p) * 0.5f, 0.5f, 0.05f, 20f); NoiseBurst(b, 0, 0.3f, 0.4f, 0.2f, 0.05f, 0.8f); }, 0.5f);
            Sfx("freeze", 0.6f, b => { for (int i = 0; i < 7; i++) NoiseBurst(b, i * 0.05f, 0.04f, 0.6f, 0.95f, 0.8f); Swell(b, 0.1f, 0.5f, 2600, 3400, Sin, 0.2f); }, 0.5f);
            Sfx("revive", 1.2f, b => { Swell(b, 0, 1.1f, NoteHz(-9), NoteHz(-9), Tri, 0.35f); Swell(b, 0.1f, 1.0f, NoteHz(-5), NoteHz(-5), Tri, 0.3f); Swell(b, 0.2f, 1.0f, NoteHz(-2), NoteHz(3), Sin, 0.3f, 0.01f, 5f); Breath(b, 0, 1.1f, 0.1f, 0.6f, 0.9f); }, 0.6f);
            Sfx("heal", 0.5f, b => { Tone(b, 0, 0.1f, 140, 120, Sin, 0.5f); Tone(b, 0.12f, 0.1f, 140, 120, Sin, 0.4f); Tone(b, 0.05f, 0.4f, NoteHz(7), NoteHz(7), Bell, 0.3f); Tone(b, 0.15f, 0.35f, NoteHz(14), NoteHz(14), Bell, 0.3f); }, 0.55f);
            Sfx("heart_vessel", 0.9f, b => { Tone(b, 0, 0.12f, 130, 110, Sin, 0.6f); Tone(b, 0.15f, 0.12f, 130, 110, Sin, 0.5f); int[] n = { 7, 11, 14, 19 }; for (int i = 0; i < n.Length; i++) Tone(b, 0.3f + i * 0.09f, 0.5f, NoteHz(n[i]), NoteHz(n[i]), Bell, 0.3f); }, 0.6f);
            Sfx("ember_get", 0.3f, b => { Tone(b, 0, 0.2f, 700, 760, Bell, 0.4f); for (int i = 0; i < 4; i++) NoiseBurst(b, i * 0.05f, 0.03f, 0.3f, 0.7f, 0.5f); }, 0.55f);
            Sfx("item_get", 0.7f, b => { int[] n = { 3, 7, 10, 15 }; float[] st = { 0, 0.08f, 0.16f, 0.26f }; for (int i = 0; i < n.Length; i++) Tone(b, st[i], i == 3 ? 0.42f : 0.12f, NoteHz(n[i]), NoteHz(n[i]), Reed, 0.35f); Tone(b, 0.26f, 0.42f, NoteHz(22), NoteHz(22), Bell, 0.15f); }, 0.6f);

            // ------------------------------------------------------------------ gear
            Sfx("warp", 0.6f, b => { Swell(b, 0, 0.55f, 1600, 200, Sin, 0.4f, 0.02f, 18f); Breath(b, 0, 0.55f, 0.4f, 0.9f, 0.2f); }, 0.55f);
            Sfx("sling_draw", 0.3f, b => Swell(b, 0, 0.28f, 150, 240, p => Saw(p) * 0.5f, 0.45f, 0.04f, 30f), 0.4f);
            Sfx("sling_snap", 0.18f, b => { Tone(b, 0, 0.15f, 520, 160, Tri, 0.6f); NoiseBurst(b, 0, 0.03f, 0.6f, 0.9f, 0.6f); }, 0.55f);
            Sfx("heavy_swing", 0.35f, b => { Breath(b, 0, 0.32f, 1f, 0.05f, 0.25f); Swell(b, 0, 0.3f, 90, 60, Sin, 0.3f); }, 0.7f);

            // ------------------------------------------------------------------ screens and talk
            Sfx("bag_open", 0.25f, b => { NoiseBurst(b, 0, 0.12f, 0.6f, 0.3f, 0.15f); Tone(b, 0.12f, 0.06f, 1500, 1300, p => Sq(p), 0.12f); Tone(b, 0.15f, 0.08f, 1100, 1000, Tri, 0.2f); }, 0.45f);
            Sfx("bag_close", 0.2f, b => { Tone(b, 0, 0.06f, 1100, 900, Tri, 0.2f); NoiseBurst(b, 0.04f, 0.12f, 0.6f, 0.25f, 0.1f); }, 0.4f);
            Sfx("ui_tab", 0.05f, b => { NoiseBurst(b, 0, 0.03f, 0.5f, 0.7f, 0.5f); Tone(b, 0, 0.04f, 1800, 1700, Sin, 0.2f); }, 0.35f);
            Sfx("ui_move", 0.04f, b => Tone(b, 0, 0.035f, 1250, 1200, Tri, 0.35f), 0.3f);
            Sfx("ui_back", 0.08f, b => Tone(b, 0, 0.07f, 700, 480, Tri, 0.4f), 0.4f);
            Sfx("ui_tick", 0.06f, b => Tone(b, 0, 0.05f, 1000, 1000, Tri, 0.4f), 0.45f);
            Sfx("equip", 0.16f, b => { NoiseBurst(b, 0, 0.06f, 0.4f, 0.4f, 0.2f); Tone(b, 0.05f, 0.1f, 1700, 1650, Bell, 0.3f); }, 0.45f);
            Sfx("book_open", 0.4f, b => { Tone(b, 0, 0.08f, 110, 80, Sin, 0.5f); for (int i = 0; i < 5; i++) NoiseBurst(b, 0.06f + i * 0.045f, 0.05f, 0.4f, 0.6f, 0.4f); }, 0.5f);
            Sfx("book_close", 0.15f, b => { NoiseBurst(b, 0, 0.06f, 0.5f, 0.5f, 0.3f); Tone(b, 0.04f, 0.09f, 120, 80, Sin, 0.6f); }, 0.5f);
            Sfx("page_turn", 0.2f, b => { Breath(b, 0, 0.16f, 0.7f, 0.6f, 0.35f); NoiseBurst(b, 0.12f, 0.04f, 0.3f, 0.7f, 0.5f); }, 0.4f);
            Sfx("map_unfold", 0.35f, b => { for (int i = 0; i < 4; i++) Breath(b, i * 0.07f, 0.1f, 0.6f, 0.5f, 0.3f); }, 0.45f);
            Sfx("map_fold", 0.25f, b => { for (int i = 0; i < 3; i++) Breath(b, i * 0.06f, 0.09f, 0.6f, 0.4f, 0.25f); }, 0.4f);
            Sfx("wheel_open", 0.18f, b => { for (int i = 0; i < 5; i++) Tone(b, i * 0.03f, 0.02f, 1300 + i * 120, 1200 + i * 120, p => Sq(p), 0.15f); }, 0.4f);
            Sfx("wheel_close", 0.14f, b => { for (int i = 0; i < 4; i++) Tone(b, i * 0.03f, 0.02f, 1700 - i * 120, 1600 - i * 120, p => Sq(p), 0.15f); }, 0.35f);
            Sfx("talk_open", 0.12f, b => { Tone(b, 0, 0.05f, 520, 600, Reed, 0.3f); Tone(b, 0.05f, 0.07f, 700, 760, Reed, 0.3f); }, 0.4f);
            Sfx("talk_next", 0.05f, b => Tone(b, 0, 0.045f, 820, 860, Tri, 0.35f), 0.35f);
            Sfx("talk_close", 0.1f, b => { Tone(b, 0, 0.04f, 700, 680, Tri, 0.3f); Tone(b, 0.04f, 0.06f, 520, 500, Tri, 0.3f); }, 0.35f);
            Sfx("talk_blip", 0.04f, b => Tone(b, 0, 0.035f, 330, 300, Reed, 0.4f, 0.004f), 0.22f);
            Sfx("sign_read", 0.2f, b => { Breath(b, 0, 0.15f, 0.6f, 0.4f, 0.25f); NoiseBurst(b, 0.1f, 0.05f, 0.3f, 0.5f, 0.3f); }, 0.4f);
            Sfx("shop_open", 0.6f, b => { Tone(b, 0, 0.55f, 1975, 1970, Bell, 0.35f); Tone(b, 0.12f, 0.45f, 2490, 2485, Bell, 0.3f); }, 0.45f);
            Sfx("quest_start", 0.6f, b => { Tone(b, 0, 0.18f, NoteHz(-2), NoteHz(-2), Reed, 0.4f, 0.02f); Tone(b, 0.18f, 0.4f, NoteHz(5), NoteHz(5), Reed, 0.4f, 0.02f, 0.006f, 5f); }, 0.5f);
            Sfx("quest_tick", 0.18f, b => { Tone(b, 0, 0.07f, NoteHz(10), NoteHz(10), Bell, 0.35f); Tone(b, 0.06f, 0.11f, NoteHz(15), NoteHz(15), Bell, 0.35f); }, 0.45f);
            Sfx("quest_done", 0.9f, b => { int[] n = { -2, 2, 5, 10 }; for (int i = 0; i < n.Length; i++) Tone(b, i * 0.1f, i == 3 ? 0.55f : 0.14f, NoteHz(n[i]), NoteHz(n[i]), Reed, 0.35f, 0.01f); Tone(b, 0.3f, 0.55f, NoteHz(14), NoteHz(14), Bell, 0.2f); Tone(b, 0.3f, 0.55f, NoteHz(17), NoteHz(17), Bell, 0.15f); }, 0.55f);
            Sfx("checkpoint", 0.5f, b => { Tone(b, 0, 0.45f, NoteHz(12), NoteHz(12), Bell, 0.3f); Tone(b, 0.08f, 0.4f, NoteHz(19), NoteHz(19), Bell, 0.25f); }, 0.45f);
            Sfx("lesson_done", 0.45f, b => { Tone(b, 0, 0.18f, NoteHz(19), NoteHz(19), Bell, 0.35f); Tone(b, 0.09f, 0.35f, NoteHz(24), NoteHz(24), Bell, 0.35f); NoiseBurst(b, 0.09f, 0.2f, 0.06f, 0.95f, 0.9f); }, 0.5f);

            // ------------------------------------------------------------------ Glim and the story
            Sfx("glim_appear", 0.8f, b => { for (int i = 0; i < 6; i++) Tone(b, i * 0.07f, 0.3f, NoteHz(12 + i * 2), NoteHz(12 + i * 2), Bell, 0.2f); Breath(b, 0, 0.7f, 0.08f, 0.9f, 0.95f); }, 0.5f);
            Sfx("glim_vanish", 0.9f, b => { for (int i = 0; i < 6; i++) Tone(b, i * 0.08f, 0.35f, NoteHz(22 - i * 2), NoteHz(22 - i * 2), Bell, 0.2f - i * 0.02f); Breath(b, 0, 0.85f, 0.08f, 0.95f, 0.9f); }, 0.5f);
            Sfx("glim_voice", 0.05f, b => Tone(b, 0, 0.045f, 1500, 1580, Bell, 0.4f, 0.003f), 0.22f);
            Sfx("sunstone_lift", 1.4f, b => { Swell(b, 0, 1.3f, NoteHz(-21), NoteHz(-21), Tri, 0.4f); Swell(b, 0.1f, 1.2f, NoteHz(-14), NoteHz(-14), Sin, 0.3f); Swell(b, 0.3f, 1.0f, NoteHz(-2), NoteHz(-2), Bell, 0.25f, 0.005f, 4f); Swell(b, 0.4f, 0.9f, NoteHz(2), NoteHz(2), Bell, 0.2f, 0.005f, 4.5f); }, 0.65f);
            Sfx("sunstone_shatter", 1.6f, b => { NoiseBurst(b, 0, 0.9f, 1f, 0.95f, 0.3f, 1.2f); for (int i = 0; i < 10; i++) Tone(b, 0.02f + i * 0.06f, 0.2f, 2400 - i * 90, 1800, Bell, 0.18f); Tone(b, 0, 0.6f, 70, 35, Sin, 0.8f); Swell(b, 0.6f, 1.0f, NoteHz(3), NoteHz(3), Bell, 0.2f); }, 0.8f);
            Sfx("time_rewind", 1.3f, b => { Swell(b, 0, 1.25f, 200, 1400, Sin, 0.35f, 0.03f, 11f); for (int i = 0; i < 14; i++) Tone(b, 1.2f - i * 0.085f, 0.03f, 2800, 2700, p => Sq(p), 0.08f); Breath(b, 0, 1.2f, 0.3f, 0.2f, 0.9f); }, 0.6f);
            Sfx("gate_open", 0.8f, b => { Swell(b, 0, 0.6f, 120, 95, p => Saw(p) * (0.6f + 0.4f * Sq(p * 0.09f)), 0.45f, 0.05f, 30f); Tone(b, 0.6f, 0.15f, 160, 70, Sin, 0.7f); NoiseBurst(b, 0.6f, 0.08f, 0.5f, 0.4f, 0.15f); }, 0.6f);

            // ------------------------------------------------------------------ the village
            Sfx("door_open", 0.45f, b => { Swell(b, 0, 0.32f, 230, 170, p => Saw(p) * (0.6f + 0.4f * Sq(p * 0.1f)), 0.35f, 0.05f, 32f); NoiseBurst(b, 0, 0.04f, 0.4f, 0.6f, 0.4f); }, 0.45f);
            Sfx("door_close", 0.25f, b => { Tone(b, 0, 0.18f, 150, 70, Sin, 0.7f); NoiseBurst(b, 0, 0.07f, 0.6f, 0.4f, 0.15f); Tone(b, 0.1f, 0.05f, 1300, 1200, p => Sq(p), 0.08f); }, 0.55f);
            Sfx("crawl", 0.4f, b => { for (int i = 0; i < 4; i++) Breath(b, i * 0.09f, 0.1f, 0.6f, 0.55f, 0.35f); }, 0.4f);
            Sfx("cage_open", 0.5f, b => { for (int i = 0; i < 4; i++) Tone(b, i * 0.05f, 0.08f, 900 + i * 60, 880 + i * 60, Bell, 0.25f); Tone(b, 0.25f, 0.25f, 520, 515, Bell, 0.4f); NoiseBurst(b, 0.25f, 0.03f, 0.5f, 0.9f, 0.7f); }, 0.5f);
            Sfx("rescue_cheer", 0.8f, b => { int[] n = { 0, 4, 7, 12 }; for (int i = 0; i < n.Length; i++) Tone(b, i * 0.08f, i == 3 ? 0.5f : 0.12f, NoteHz(n[i]), NoteHz(n[i]), Reed, 0.35f); Swell(b, 0.05f, 0.5f, 420, 640, Saw, 0.08f, 0.03f, 7f); }, 0.55f);
            Sfx("ghost_release", 1.2f, b => { Swell(b, 0, 1.1f, 330, 880, Sin, 0.4f, 0.03f, 5f); Swell(b, 0.1f, 1.0f, 440, 1175, Sin, 0.25f, 0.03f, 5.5f); Breath(b, 0, 1.1f, 0.2f, 0.4f, 0.8f); }, 0.5f);
            Sfx("chest_open", 0.5f, b => { Swell(b, 0, 0.3f, 200, 260, p => Saw(p) * (0.6f + 0.4f * Sq(p * 0.1f)), 0.3f, 0.04f, 30f); Tone(b, 0.3f, 0.1f, 140, 90, Sin, 0.6f); NoiseBurst(b, 0.3f, 0.05f, 0.4f, 0.5f, 0.2f); Tone(b, 0.04f, 0.05f, 1400, 1300, p => Sq(p), 0.08f); }, 0.55f);
            Sfx("dog_grumble", 0.6f, b => Growl(b, 0, 0.55f, 120, 100, 0.4f, 0.1f, 22f), 0.45f);
            Sfx("paw_hop", 0.12f, b => { Tone(b, 0, 0.08f, 220, 140, Sin, 0.5f); NoiseBurst(b, 0, 0.04f, 0.3f, 0.3f, 0.15f); }, 0.4f);
            Sfx("cloth_flap", 0.3f, b => { for (int i = 0; i < 3; i++) NoiseBurst(b, i * 0.06f, 0.07f, 0.6f, 0.4f, 0.2f, 1f); }, 0.45f);
            Sfx("blow_out", 0.35f, b => Breath(b, 0, 0.32f, 0.8f, 0.5f, 0.15f), 0.45f);
            Sfx("candle_light", 0.3f, b => { NoiseBurst(b, 0, 0.04f, 0.6f, 0.9f, 0.7f); Breath(b, 0.03f, 0.25f, 0.4f, 0.15f, 0.08f); }, 0.45f);
            Sfx("lamp_flare", 0.9f, b => { Swell(b, 0, 0.85f, 110, 130, Saw, 0.15f); Swell(b, 0.05f, 0.8f, NoteHz(-2), NoteHz(-2), Bell, 0.3f, 0.006f, 4f); Breath(b, 0, 0.8f, 0.25f, 0.1f, 0.2f); }, 0.5f);
            Sfx("sleep", 1.6f, b => { Swell(b, 0, 0.9f, 300, 200, Reed, 0.25f, 0.02f, 4f); Breath(b, 0, 0.9f, 0.2f, 0.2f, 0.1f); Breath(b, 1.0f, 0.55f, 0.25f, 0.08f, 0.05f); }, 0.4f);

            // ------------------------------------------------------------------ traps
            Sfx("boing", 0.35f, b => Tone(b, 0, 0.33f, 180, 520, p => Sin(p) * 0.7f + Tri(p) * 0.3f, 0.6f, 0.005f, 0.12f, 18f), 0.55f);
            Sfx("spear_thrust", 0.25f, b => { Breath(b, 0, 0.12f, 0.7f, 0.5f, 0.9f); Tone(b, 0.1f, 0.15f, 1100, 1050, Bell, 0.3f); NoiseBurst(b, 0.1f, 0.03f, 0.5f, 0.6f, 0.3f); }, 0.55f);
            Sfx("sand_sink", 0.6f, b => { Breath(b, 0, 0.55f, 0.8f, 0.3f, 0.08f); Swell(b, 0, 0.5f, 160, 90, Sin, 0.2f, 0.06f, 9f); }, 0.5f);
            Sfx("ice_spike", 0.35f, b => { for (int i = 0; i < 4; i++) NoiseBurst(b, i * 0.03f, 0.04f, 0.6f, 0.95f, 0.8f); Tone(b, 0.05f, 0.28f, 2200, 3300, Bell, 0.25f); }, 0.5f);
            Sfx("light_beam", 0.7f, b => { Swell(b, 0, 0.65f, 1320, 1320, p => Sin(p) + 0.3f * Sq(p * 0.5f), 0.25f, 0.01f, 40f); Breath(b, 0, 0.65f, 0.3f, 0.9f, 0.95f); }, 0.5f);
            Sfx("beam_charge", 0.6f, b => { Swell(b, 0, 0.58f, 300, 1500, Sin, 0.35f, 0.02f, 25f); Swell(b, 0, 0.58f, 450, 2250, Tri, 0.12f); }, 0.5f);
            Sfx("light_burst", 0.8f, b => { NoiseBurst(b, 0, 0.6f, 0.7f, 0.95f, 0.4f, 1.3f); Tone(b, 0, 0.7f, 1760, 880, Bell, 0.3f); Tone(b, 0, 0.4f, 120, 50, Sin, 0.5f); }, 0.6f);
            Sfx("metal_break", 0.45f, b => { Tone(b, 0, 0.35f, 700, 520, Bell, 0.4f); Tone(b, 0.03f, 0.3f, 1250, 980, Bell, 0.25f); NoiseBurst(b, 0, 0.15f, 0.7f, 0.9f, 0.4f); }, 0.6f);
            Sfx("acid_sizzle", 0.5f, b => { NoiseBurst(b, 0, 0.5f, 0.5f, 0.95f, 0.85f, 1f); for (int i = 0; i < 5; i++) Tone(b, i * 0.08f, 0.03f, 1800, 1600, Sin, 0.1f); }, 0.45f);

            // ------------------------------------------------------------------ creatures
            Sfx("penguin_squawk", 0.25f, b => { Swell(b, 0, 0.12f, 700, 900, Reed, 0.5f, 0.05f, 40f); Swell(b, 0.1f, 0.14f, 850, 620, Reed, 0.5f, 0.05f, 40f); }, 0.5f);
            Sfx("mummy_groan", 0.8f, b => { Growl(b, 0, 0.75f, 110, 85, 0.35f, 0.06f, 9f); Breath(b, 0, 0.75f, 0.4f, 0.1f, 0.05f); }, 0.55f);
            Sfx("cloth_whip", 0.25f, b => { Breath(b, 0, 0.2f, 0.9f, 0.15f, 0.5f); NoiseBurst(b, 0.15f, 0.06f, 0.4f, 0.4f, 0.2f); }, 0.5f);
            Sfx("cloth_tear", 0.25f, b => { for (int i = 0; i < 8; i++) NoiseBurst(b, i * 0.025f, 0.03f, 0.6f, 0.6f, 0.4f); }, 0.5f);
            Sfx("cloth_wrap", 0.35f, b => { for (int i = 0; i < 4; i++) Breath(b, i * 0.07f, 0.1f, 0.6f, 0.3f, 0.2f); Tone(b, 0.28f, 0.06f, 200, 150, Sin, 0.3f); }, 0.45f);
            Sfx("mimic_snarl", 0.45f, b => { NoiseBurst(b, 0, 0.04f, 0.6f, 0.5f, 0.3f); Tone(b, 0, 0.05f, 180, 120, Sin, 0.5f); Growl(b, 0.04f, 0.4f, 160, 130, 0.35f, 0.15f, 30f); }, 0.55f);
            Sfx("lid_chomp", 0.2f, b => { Tone(b, 0, 0.1f, 170, 90, Sin, 0.7f); NoiseBurst(b, 0, 0.05f, 0.7f, 0.5f, 0.2f); Tone(b, 0.08f, 0.1f, 160, 90, Sin, 0.6f); NoiseBurst(b, 0.08f, 0.05f, 0.6f, 0.5f, 0.2f); }, 0.6f);
            Sfx("worm_rumble", 0.7f, b => { Breath(b, 0, 0.68f, 0.9f, 0.04f, 0.03f); Swell(b, 0, 0.6f, 55, 70, Saw, 0.3f, 0.1f, 14f); }, 0.6f);
            Sfx("sand_burst", 0.45f, b => { NoiseBurst(b, 0, 0.42f, 0.9f, 0.5f, 0.1f, 1.2f); Tone(b, 0, 0.2f, 120, 60, Sin, 0.5f); }, 0.6f);
            Sfx("sand_dive", 0.55f, b => { Breath(b, 0, 0.5f, 0.9f, 0.3f, 0.06f); Tone(b, 0.35f, 0.15f, 100, 50, Sin, 0.4f); }, 0.6f);
            Sfx("spit", 0.2f, b => { NoiseBurst(b, 0, 0.06f, 0.7f, 0.6f, 0.3f); Tone(b, 0, 0.15f, 600, 220, Sin, 0.4f); }, 0.5f);
            Sfx("shroom_wake", 0.25f, b => { Tone(b, 0, 0.2f, 180, 420, p => Sin(p) * 0.8f + Tri(p) * 0.2f, 0.55f, 0.01f, 0.08f, 22f); }, 0.5f);
            Sfx("shroom_swell", 0.4f, b => Swell(b, 0, 0.38f, 300, 900, Sin, 0.45f, 0.04f, 16f), 0.45f);
            Sfx("spore_puff", 0.4f, b => { Breath(b, 0, 0.35f, 0.8f, 0.25f, 0.1f); Tone(b, 0, 0.06f, 200, 120, Sin, 0.35f); }, 0.5f);
            Sfx("egg_hatch", 0.35f, b => { for (int i = 0; i < 3; i++) NoiseBurst(b, i * 0.04f, 0.04f, 0.6f, 0.85f, 0.6f); Tone(b, 0.12f, 0.2f, 260, 120, p => Sin(p) * 0.7f + Saw(p) * 0.3f, 0.4f, 0.01f, 0.1f, 18f); }, 0.5f);
            Sfx("hawk_screech", 0.5f, b => { Swell(b, 0, 0.45f, 2200, 1500, p => Saw(p) * 0.6f + Sin(p) * 0.4f, 0.4f, 0.04f, 35f); Breath(b, 0, 0.4f, 0.25f, 0.9f, 0.7f); }, 0.5f);
            Sfx("wing_flap", 0.35f, b => { Breath(b, 0, 0.15f, 1f, 0.06f, 0.2f); Breath(b, 0.16f, 0.15f, 0.8f, 0.06f, 0.2f); }, 0.6f);
            Sfx("moth_flutter", 0.3f, b => { for (int i = 0; i < 6; i++) NoiseBurst(b, i * 0.045f, 0.035f, 0.4f, 0.35f, 0.2f); }, 0.4f);
            Sfx("glint_wake", 0.35f, b => { for (int i = 0; i < 4; i++) Tone(b, i * 0.05f, 0.18f, 2600 + i * 300, 2600 + i * 300, Bell, 0.2f); }, 0.45f);
            Sfx("drone_lock", 0.5f, b => { for (int i = 0; i < 5; i++) Tone(b, i * 0.09f, 0.05f, 1800, 1800, p => Sq(p, 0.5f), 0.2f); }, 0.4f);
            Sfx("laser_bolt", 0.25f, b => { Tone(b, 0, 0.22f, 2400, 400, p => Sq(p, 0.3f), 0.3f); NoiseBurst(b, 0, 0.1f, 0.3f, 0.95f, 0.8f); }, 0.5f);
            Sfx("snow_burst", 0.35f, b => { for (int i = 0; i < 4; i++) NoiseBurst(b, i * 0.02f, 0.12f, 0.6f, 0.55f, 0.3f); Tone(b, 0, 0.08f, 150, 90, Sin, 0.3f); }, 0.5f);
            Sfx("snow_crunch", 0.15f, b => { for (int i = 0; i < 3; i++) NoiseBurst(b, i * 0.03f, 0.05f, 0.6f, 0.6f, 0.35f); }, 0.45f);
            Sfx("beetle_click", 0.18f, b => { for (int i = 0; i < 4; i++) NoiseBurst(b, i * 0.035f, 0.012f, 0.8f, 0.95f, 0.9f); Tone(b, 0, 0.12f, 900, 600, p => Sq(p, 0.15f), 0.1f); }, 0.45f);
            Sfx("spider_drop", 0.3f, b => { Tone(b, 0, 0.28f, 1800, 500, Sin, 0.3f); Breath(b, 0, 0.28f, 0.2f, 0.9f, 0.6f); }, 0.4f);
            Sfx("crystal_skitter", 0.25f, b => { for (int i = 0; i < 5; i++) Tone(b, i * 0.045f, 0.05f, 2400 + (i % 2) * 400, 2300, Bell, 0.2f); }, 0.45f);
            Sfx("crystal_split", 0.4f, b => { NoiseBurst(b, 0, 0.1f, 0.7f, 0.95f, 0.6f); Tone(b, 0, 0.35f, 1900, 1880, Bell, 0.3f); Tone(b, 0.03f, 0.3f, 2530, 2510, Bell, 0.25f); }, 0.5f);

            // ------------------------------------------------------------------ bosses
            Sfx("boss_roar_big", 1.0f, b => Growl(b, 0, 0.95f, 85, 60, 0.6f, 0.14f, 26f), 0.85f);
            Sfx("boss_leap", 0.45f, b => { Growl(b, 0, 0.2f, 140, 170, 0.4f); Breath(b, 0.1f, 0.33f, 0.8f, 0.06f, 0.25f); }, 0.7f);
            Sfx("boss_hurt", 0.35f, b => { Growl(b, 0, 0.3f, 180, 120, 0.5f, 0.12f, 30f); NoiseBurst(b, 0, 0.05f, 0.5f, 0.6f, 0.3f); }, 0.7f);
            Sfx("boss_death", 1.8f, b => { Growl(b, 0, 1.2f, 140, 45, 0.6f, 0.18f, 20f); NoiseBurst(b, 0.7f, 1.1f, 0.8f, 0.06f, 0.02f, 1f); Tone(b, 0.8f, 0.8f, 70, 30, Sin, 0.7f); }, 0.85f);
            Sfx("yeti_roar", 0.9f, b => { Breath(b, 0, 0.15f, 0.6f, 0.1f, 0.2f); Growl(b, 0.1f, 0.75f, 120, 90, 0.55f, 0.1f, 18f); }, 0.8f);
            Sfx("bull_bellow", 0.9f, b => { Swell(b, 0, 0.85f, 95, 75, p => Saw(p) * 0.6f + Sq(p, 0.5f) * 0.4f, 0.5f, 0.05f, 6f); Swell(b, 0.05f, 0.75f, 190, 150, Saw, 0.2f, 0.05f, 6f); Breath(b, 0, 0.85f, 0.3f, 0.1f, 0.05f); }, 0.8f);
            Sfx("spider_hiss", 0.6f, b => { NoiseBurst(b, 0, 0.55f, 0.7f, 0.95f, 0.7f, 0.8f); for (int i = 0; i < 8; i++) NoiseBurst(b, i * 0.06f, 0.015f, 0.5f, 0.9f, 0.9f); }, 0.6f);
            Sfx("spider_skitter", 0.35f, b => { for (int i = 0; i < 10; i++) NoiseBurst(b, i * 0.03f, 0.012f, 0.7f, 0.8f, 0.7f); }, 0.5f);
            Sfx("crystal_groan", 1.0f, b => { Swell(b, 0, 0.95f, 160, 120, p => Saw(p) * 0.5f + Bell(p * 3f) * 0.5f, 0.45f, 0.04f, 12f); Breath(b, 0, 0.9f, 0.25f, 0.6f, 0.3f); }, 0.7f);
            Sfx("crystal_hum", 0.9f, b => { Swell(b, 0, 0.85f, 520, 540, Bell, 0.4f, 0.01f, 6f); Swell(b, 0.1f, 0.75f, 780, 810, Sin, 0.25f, 0.01f, 6.5f); }, 0.55f);
            Sfx("crystal_ring", 0.8f, b => { Tone(b, 0, 0.75f, 1568, 1560, Bell, 0.4f); Tone(b, 0, 0.6f, 2350, 2340, Bell, 0.2f); }, 0.5f);
            Sfx("queen_screech", 0.7f, b => { Swell(b, 0, 0.65f, 1400, 900, p => Saw(p) * 0.5f + Sq(p, 0.2f) * 0.5f, 0.35f, 0.06f, 45f); NoiseBurst(b, 0, 0.6f, 0.3f, 0.95f, 0.8f, 1f); }, 0.65f);
            Sfx("eclipse_tell", 0.8f, b => { Tone(b, 0, 0.75f, NoteHz(-26), NoteHz(-26), Reed, 0.4f, 0.02f); Tone(b, 0, 0.75f, NoteHz(-23), NoteHz(-23), Reed, 0.3f, 0.02f); Tone(b, 0, 0.75f, NoteHz(-19), NoteHz(-19), Saw, 0.2f, 0.02f); }, 0.7f);
            Sfx("eclipse_roar", 1.1f, b => { Growl(b, 0, 1.0f, 100, 80, 0.5f, 0.1f, 22f); Swell(b, 0.05f, 0.95f, NoteHz(-26), NoteHz(-26), Reed, 0.25f); }, 0.85f);
            Sfx("teleport_blink", 0.4f, b => { Tone(b, 0, 0.15f, 400, 1600, Sin, 0.4f); Tone(b, 0.15f, 0.2f, 1600, 500, Sin, 0.3f); Breath(b, 0, 0.35f, 0.2f, 0.9f, 0.6f); }, 0.5f);
            Sfx("stone_grind", 0.8f, b => { for (int i = 0; i < 12; i++) NoiseBurst(b, i * 0.06f, 0.08f, 0.7f, 0.2f, 0.1f, 1f); Swell(b, 0, 0.75f, 60, 50, Saw, 0.3f, 0.1f, 15f); }, 0.7f);
            Sfx("stone_lid_grind", 0.7f, b => { for (int i = 0; i < 10; i++) NoiseBurst(b, i * 0.06f, 0.07f, 0.6f, 0.3f, 0.12f, 1f); Tone(b, 0.6f, 0.1f, 120, 60, Sin, 0.5f); }, 0.6f);
            Sfx("steam_horn", 0.9f, b => { Swell(b, 0, 0.85f, 175, 170, p => Saw(p) * 0.5f + Sq(p) * 0.5f, 0.4f); Swell(b, 0, 0.85f, 220, 214, Saw, 0.3f); Breath(b, 0, 0.85f, 0.3f, 0.5f, 0.4f); }, 0.7f);
            Sfx("steam_vent", 0.7f, b => { NoiseBurst(b, 0, 0.7f, 0.9f, 0.95f, 0.85f, 0.7f); }, 0.5f);
            Sfx("gear_grind", 0.7f, b => { for (int i = 0; i < 14; i++) Tone(b, i * 0.045f, 0.04f, 700 + (i % 3) * 140, 650, p => Sq(p, 0.2f), 0.15f); Swell(b, 0, 0.65f, 1100, 900, Saw, 0.15f, 0.06f, 30f); NoiseBurst(b, 0, 0.6f, 0.3f, 0.7f, 0.5f, 1f); }, 0.6f);
            Sfx("kraken_bellow", 1.1f, b => { Growl(b, 0, 1.0f, 70, 55, 0.55f, 0.16f, 12f); for (int i = 0; i < 6; i++) Tone(b, 0.1f + i * 0.13f, 0.08f, 300, 160, Sin, 0.15f); }, 0.85f);
            Sfx("ink_squirt", 0.35f, b => { NoiseBurst(b, 0, 0.3f, 0.7f, 0.35f, 0.1f, 1f); Tone(b, 0, 0.2f, 400, 150, Sin, 0.35f); }, 0.55f);
            Sfx("tentacle_lash", 0.35f, b => { Breath(b, 0, 0.22f, 0.9f, 0.08f, 0.35f); Tone(b, 0.2f, 0.12f, 180, 80, Sin, 0.6f); NoiseBurst(b, 0.2f, 0.08f, 0.6f, 0.4f, 0.15f); }, 0.65f);
            Sfx("shroom_groan", 0.9f, b => { Swell(b, 0, 0.85f, 90, 70, p => Saw(p) * 0.5f + Sin(p) * 0.5f, 0.5f, 0.08f, 5f); Breath(b, 0, 0.85f, 0.3f, 0.12f, 0.06f); }, 0.7f);
            Sfx("heart_throb", 0.6f, b => { Tone(b, 0, 0.18f, 80, 50, Sin, 0.9f); Tone(b, 0.22f, 0.25f, 75, 45, Sin, 0.8f); }, 0.75f);
            Sfx("tomb_moan", 1.0f, b => { Growl(b, 0, 0.95f, 95, 75, 0.4f, 0.05f, 7f); Breath(b, 0, 0.95f, 0.45f, 0.12f, 0.06f); }, 0.7f);
            Sfx("warden_wail", 0.9f, b => { Swell(b, 0, 0.85f, 520, 400, Sin, 0.45f, 0.05f, 6f); Swell(b, 0.05f, 0.8f, 560, 430, Sin, 0.3f, 0.05f, 6.5f); Breath(b, 0, 0.8f, 0.15f, 0.08f, 0.05f); }, 0.55f);
        }
    }
}

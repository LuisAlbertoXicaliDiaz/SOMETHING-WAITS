using System;
using SomethingWaits.World;
using UnityEngine;

namespace SomethingWaits.Players
{
    /// <summary>Lo que el esqueleto ofrece a las cinemáticas: sus movimientos de Blender, las manos y las punteras.</summary>
    public sealed partial class CharacterSkeleton : IFilmBody
    {
        private readonly float[] closing = new float[2], toeBend = new float[2];
        private MotionSet acting, playing; // las actuaciones (Resources/Cine) y los movimientos del juego
        private readonly MotionPose sampled = new MotionPose();

        /// <summary>«Movimientos_Tecnico» → «Tecnico».</summary>
        private string Who => Motion != null ? Motion.name.Substring(Motion.name.IndexOf('_') + 1) : string.Empty;

        int IFilmBody.Person => Enum.TryParse(Who, out PlayerLook look) ? (int)look : 0;
        Vector3[] IFilmBody.Rest => RestPose;
        Vector2 IFilmBody.Grasp => new(PalmReach, PalmDepth);

        private MotionClip Find(string name)
        {
            if (playing == null)
            {
                playing = MotionSet.Of(Motion, RestPose);
                acting = MotionSet.Of(Resources.Load<TextAsset>("Cine/Cine_" + Who), RestPose);
            }
            return acting?.Find(name) ?? playing?.Find(name);
        }

        bool IFilmBody.TryClip(string name, out FilmClip clip)
        {
            var c = Find(name);
            clip = c != null ? new FilmClip(c.Seconds, c.Loop, c.Metres) : default;
            return c != null;
        }

        void IFilmBody.Sample(string name, float at, FilmPose to)
        {
            var c = Find(name);
            if (c == null) return;
            c.Sample(at, sampled);
            to.Hips = sampled.Hips;
            for (int i = 0; i < FilmPose.Bones; i++) to.Turn[i] = sampled.Turn[i];
            // En las actuaciones, los dos primeros extras son las manos (cine.py); en los movimientos del juego significan otra cosa.
            bool acted = acting != null && acting.Find(name) == c;
            (to.Left, to.Right) = acted ? (sampled.Extra[0], sampled.Extra[1]) : (0f, 0f);
        }

        void IFilmBody.Close(int side, float closed) => closing[side] = Mathf.Clamp01(closed);
        void IFilmBody.Palm(int side, Quaternion hand, out Vector3 fingers, out Vector3 palm)
        {
            var real = hand * Offset[side == 0 ? (int)CharacterBone.LeftHand : (int)CharacterBone.RightHand];
            (fingers, palm) = (real * FingerDirection[side], real * PalmNormal[side]);
        }

        void IFilmBody.Toes(float left, float right) => (toeBend[0], toeBend[1]) = (left, right);
    }
}

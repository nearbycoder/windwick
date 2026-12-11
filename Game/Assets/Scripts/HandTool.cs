using UnityEngine;
using static Windwick.Models;

namespace Windwick
{
    public sealed partial class WindwickGame
    {
        private int previewHead = -1;
        Transform[] housings, mechanisms;
        Transform gaugeNeedle;
        static readonly Vector3 DialAxis = new Vector3(-.18f, .31f, -1f).normalized;

        // Bearing and pickup positions in metres relative to each fixed housing.
        // The oscillating heads use the same cycle rate as the rotary drives.
        readonly struct Drive
        {
            public readonly Vector3 Pivot, Mouth, Axis;
            public readonly float Rpm;
            public Drive(float y, float z, float mouthY, float mouthZ, Vector3 axis, float rpm)
            {
                Pivot = new Vector3(0, y, z);
                Mouth = new Vector3(0, mouthY, mouthZ);
                Axis = axis;
                Rpm = rpm;
            }
        }

        // Matches Attachments. The swept comb and rake have custom motion below.
        static readonly Drive[] Drives = {
            new Drive(0,      0,     .008f, .080f, Vector3.zero,    480), // comb
            new Drive(-.040f, .172f,-.070f, .062f, Vector3.right,   165), // reel
            new Drive(-.092f, .166f,-.128f, .078f, Vector3.up,      215), // crown
            new Drive(0,      .087f,-.062f, .239f, Vector3.forward, 340), // vacuum
            new Drive(0,      .074f,-.014f, .028f, Vector3.right,   230), // rake
            new Drive(-.024f, .128f,-.014f, .028f, Vector3.right,   131), // auger
            new Drive(-.024f, .128f,-.014f, .028f, Vector3.right,   148), // salvage roller
            new Drive(-.024f, .128f,-.014f, .028f, Vector3.right,   172), // prism
            new Drive(-.024f, .128f,-.014f, .028f, Vector3.right,   192), // heat jet
            new Drive(-.070f, .118f,-.092f, .095f, Vector3.up,      157)  // star
        };

        Vector3 Intake => head ? head.TransformPoint(Drives[headID].Mouth) : rig.position;

        void AssembleRig()
        {
            rig.gameObject.layer = 8;
            Transform Part(Transform parent, string id, Vector3 at)
            {
                Transform part = Place(parent, id, at, 1, 0, Enamel, false);
                part.gameObject.layer = 8;
                return part;
            }

            Part(rig, "glove", Vector3.zero);
            gaugeNeedle = Part(rig, "rigNeedle", new Vector3(-.009f, .017f, -.131f) + DialAxis * .010f);
            housings = new Transform[Attachments.Length];
            mechanisms = new Transform[Attachments.Length];
            for (int i = 0; i < Attachments.Length; ++i)
            {
                string id = Attachments[i];
                housings[i] = Part(rig, id, new Vector3(0, 0, .505f));
                housings[i].gameObject.SetActive(false);
                mechanisms[i] = Part(housings[i], id + "Motion", Drives[i].Pivot);
            }
        }

        void AnimateRig(float dt, float bob)
        {
            int level = game.Level(Module.Head);
            int id = pull && !trim ? 3 : game.Special ? SpecialIDs[game.Region] :
                     level >= 3 ? 2 : level >= 1 ? 1 : 0;
            if (survey && previewHead >= 0 && previewHead < housings.Length) id = previewHead;

            if (headID != id)
            {
                if (head) head.gameObject.SetActive(false);
                headID = id;
                head = housings[id];
                head.gameObject.SetActive(true);
            }

            float scale = id == 3 ? 1 + Mathf.Min(4, game.Level(Module.Fan)) * .05f :
                          (id == 1 && level == 2 || id == 2 && level == 4) ? 1.17f : 1f;
            if (head.localScale.x != scale) head.localScale = Vector3.one * scale;

            Drive drive = Drives[id];
            Transform movingPart = mechanisms[id];
            motor = Mathf.MoveTowards(motor, trim || pull ? 1 : 0, dt * 7.8f);
            spin = Mathf.Repeat(spin + dt * motor * drive.Rpm * 6f, 360f);
            if (id == 0)
                movingPart.localPosition = drive.Pivot + Vector3.right * (.015f * motor * Mathf.Sin(spin * Mathf.Deg2Rad));
            else
            {
                float angle = id == 4 ? 12f * motor * Mathf.Sin(spin * Mathf.Deg2Rad) : spin;
                movingPart.localRotation = Quaternion.AngleAxis(angle, drive.Axis);
            }

            float fill = Mathf.Clamp01((float)game.Bag / game.Capacity);
            gaugeNeedle.localRotation = Quaternion.AngleAxis(260f * fill, DialAxis);
            float shake = steady ? 0 : motor * .002f * Mathf.Sin(simClock * 53f);
            float sway = steady ? 0 : Mathf.Sin(step * .5f) * .012f;
            rig.localPosition = new Vector3(.385f + sway, -.17f - bob * .55f + shake, .732f + motor * .035f);
            rig.localRotation = Quaternion.Euler(10f + motor * 7f, -26f + sway * 80f, 3f);
        }
    }
}

using UnityEngine;

using System.Collections.Generic;
using static Kingdom.Hero;


namespace Kingdom
{
    public sealed partial class Court
    {

        readonly List<(MeshRenderer renderer, Bounds bounds)> walls = new();
        Transform beacon, village;
        int sector = -1;
        Vector3 finale;
        void BuildVillage()
        {
            village = Village.Build(transform);
            foreach (var renderer in village.GetComponentsInChildren<MeshRenderer>())
                if (renderer.bounds.max.y > 1.7f)
                {
                    var bounds = renderer.bounds;
                    bounds.Expand(2.5f);
                    walls.Add((renderer, bounds));
                }
            eye.farClipPlane = 65;
            RenderSettings.fogStartDistance = 23;
            RenderSettings.fogEndDistance = 57;
            RenderSettings.fogColor = eye.backgroundColor = Grove.Tint(0xb5dcf4);
            RenderSettings.ambientSkyColor = Grove.Tint(0xfff4e1);
            RenderSettings.ambientEquatorColor = Grove.Tint(0xb4c7da);
            RenderSettings.ambientGroundColor = Grove.Tint(0xccaa85);
            RenderSettings.sun.intensity = 1.12f;
            beacon = Grove.Node("Rally", transform, Vector3.zero);
            Grove.Ring(beacon, 3.5f, Ink.Mint, .16f);
            Grove.Ring(beacon, 3.2f, Ink.Gold, .07f);
            Village.Lotus(beacon, 1.25f);
            var light = Grove.Node("Beacon", beacon, Vector3.up * 2).gameObject.AddComponent<Light>();
            light.color = Grove.Tint(Ink.Mint); light.range = 8; light.intensity = 9;
        }

        void Frame()
        {
            if (sector != King.Sector.Value)
            {
                sector = King.Sector.Value;
                if (sector > 0)
                {
                    music.PlayOneShot(KingdomArt.Art.heal);
                    ArmyView.Fx(2, beacon.position, 2);
                }
                beacon.position = Defense.Shrine + Vector3.up * .12f;
            }
            beacon.gameObject.SetActive(phase == 2);
            bool air = local.Flying;
            if (phase >= 3)
            {
                eye.transform.position = finale + new Vector3(0, 2.1f, -6.15f);
                eye.transform.LookAt(finale + Vector3.up * 1.4f);
            }
            else
            {
                aim = Vector3.Lerp(aim, local.Position.Value, 1 - Mathf.Exp(-9 * Time.deltaTime));
                if (demo)
                {
                    float angle = Mathf.Sin(clock * .47f) * (air ? 30 : 19);
                    if (sector == Defense.Names.Length - 1 && Defense.Range(aim, Defense.Shrine) < 14) angle = 12 + Mathf.Sin(King.TimeInBattle.Value * .5f) * 65;
                    yaw = Mathf.LerpAngle(yaw, angle, Time.deltaTime * 2);
                }
                var dir = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
                float pull = sector == Defense.Names.Length - 1 ? Mathf.InverseLerp(27, 18, Defense.Range(aim, Defense.Shrine)) : 0;
                eye.transform.position = aim - dir * ((air ? 10.4f : 9.4f) + pull * 5) + Vector3.up * ((air ? 10 : 8.5f) + pull * 5);
                eye.transform.LookAt(aim + dir * 2.4f + Vector3.up * (air ? -.8f : 1.65f) + Vector3.up * pull * 1.1f);
            }
            var delta = (phase >= 3 ? finale : aim) + Vector3.up - eye.transform.position;
            var ray = new Ray(eye.transform.position, delta);
            float distance = delta.magnitude;
            foreach (var (r, b) in walls)
            {
                bool hidden = Mathf.Abs(b.center.z - aim.z) < distance + b.extents.z && b.IntersectRay(ray, out float d) && d < distance;
                if (r.forceRenderingOff != hidden) r.forceRenderingOff = hidden;
            }
        }

    }
}

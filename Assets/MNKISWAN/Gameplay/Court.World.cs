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
        readonly List<Mesh> scenery = new();
        void OnDestroy()
        {
            foreach (var mesh in scenery) Destroy(mesh);
        }

        void BuildVillage()
        {
            village = Village.Build(transform);
            if (Title.Phone) Grove.BatchVillage(village,scenery);
            foreach (var renderer in village.GetComponentsInChildren<MeshRenderer>())
                if (renderer.bounds.max.y > 1.7f)
                {
                    var bounds = renderer.bounds;
                    bounds.Expand(2.5f);
                    walls.Add((renderer, bounds));
                }
            bool phone = Title.Phone;
            eye.farClipPlane = phone ? 49 : 65;
            RenderSettings.fogStartDistance = 23;
            RenderSettings.fogEndDistance = phone ? 43 : 57;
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

        SkinnedMeshRenderer partnerSkin;
        int locked = -1;
        float pitch, facingUntil;
        bool HasLock => locked >= Defense.Patrol && locked < King.Units.Count &&
            King.Units[locked].HP > 0 && Defense.Range(King.Position.Value, King.Units[locked].Point) < 21;
        void ToggleLock()
        {
            locked = HasLock ? -1 : Defense.Nearest(King.Position.Value, 20);
        }
        void GroundView()
        {
            if (!HasLock && locked>=0)
                locked = TouchMode && phase==1 ? Defense.Nearest(King.Position.Value, 10) : -1;
            if (Input.GetKeyDown(KeyCode.Tab) || (!TouchMode && Input.GetMouseButtonDown(2))) ToggleLock();
            King.LockedEnemy = locked;
            if (HasLock)
            {
                var delta = Defense.Flat(King.Units[locked].Point - King.Position.Value);
                if (delta.sqrMagnitude > .3f)
                {
                    float target = Mathf.Atan2(delta.x, delta.z)*Mathf.Rad2Deg;
                    float step = Mathf.DeltaAngle(yaw,target)*(1-Mathf.Exp(-10*Time.deltaTime));
                    float limit = 240*Time.deltaTime;
                    yaw += TouchMode ? Mathf.Clamp(step,-limit,limit) : step;
                }
            }
            else if (!TouchMode && Input.GetMouseButton(1))
                pitch = Mathf.Clamp(pitch - Input.GetAxisRaw("Mouse Y") * 2, -10, 12);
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
            eye.fieldOfView = phase >= 3 || air ? 55 : 61;
            if (phase >= 3)
            {
                eye.transform.position = finale + new Vector3(0, 2.1f, -7.35f);
                eye.transform.LookAt(finale + Vector3.up * (phase==3 ? 1.06f : 1.4f));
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
                if (air)
                {
                    eye.transform.position = aim - dir * (10.4f + pull * 5) + Vector3.up * (10 + pull * 5);
                    eye.transform.LookAt(aim + dir * 2.4f + Vector3.up * (-.8f + pull * 1.1f));
                }
                else
                {
                    // Orbit the shoulder pivot. Keep the horizon visible even in the boss arena.
                    var right = Vector3.Cross(Vector3.up, dir);
                    float angle = HasLock ? 13 : 12 + pitch;
                    var pivot = Defense.Flat(aim) + Vector3.up * (1.67f + aim.y * .42f);
                    var orbit = Quaternion.Euler(angle, yaw, 0) * Vector3.forward;
                    eye.transform.position = pivot + right * .94f - orbit * (5.65f + pull * .85f);
                    eye.transform.LookAt(pivot + right * .58f + dir * 2.5f - Vector3.up * .47f);
                }
            }
            var delta = (phase >= 3 ? finale : aim) + Vector3.up - eye.transform.position;
            // SWAN can fly directly between MNKI and his shoulder camera.
            // Only hide the local foreground obstruction while it covers the fight.
            if (partnerSkin && !air)
            {
                var feet = eye.WorldToViewportPoint(swan.Root.position);
                bool inFront = phase==1 && feet.z>0 && feet.z<delta.magnitude-.65f;
                partnerSkin.forceRenderingOff = inFront && Mathf.Abs(feet.x-.47f)<.19f && feet.y<.8f;
            }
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

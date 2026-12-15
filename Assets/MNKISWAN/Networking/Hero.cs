using Unity.Netcode;
using UnityEngine;

namespace Kingdom
{
    // Lives on the sample's persistent, connection-owned default player prefab.
    public sealed class Hero : NetworkBehaviour
    {
        public static Hero King, Swan;
        public bool Flying => OwnerClientId != Unity.Netcode.NetworkManager.ServerClientId;
        public readonly NetworkVariable<bool> Ready = new();
        public readonly NetworkVariable<Vector3> Position = new();
        public readonly NetworkVariable<int> Health = new(100);
        public readonly NetworkVariable<float> SpecialReady = new();
        public readonly NetworkVariable<Vector3> Focus = new();
        public readonly NetworkVariable<float> Stamina = new(100);
        public readonly NetworkVariable<float> GuardUntil = new();
        public readonly NetworkVariable<float> WardUntil = new();
        public readonly NetworkVariable<float> WardReady = new();
        public readonly NetworkVariable<float> RiposteUntil = new();
        public readonly NetworkVariable<float> Mana = new(75);
        public readonly NetworkVariable<float> CallReady = new();
        public readonly NetworkVariable<float> BondUntil = new();
        internal float RecoverAt, HeavyAt, ParryReady;
        public readonly NetworkVariable<int> Round = new();
        public readonly NetworkVariable<int> ReplayVote = new();
        public readonly NetworkVariable<int> Tier = new();
        public readonly NetworkVariable<float> DuetUntil = new(), DuetReady = new(), MobilityReady = new();
        public readonly NetworkVariable<float> GaleReady = new();
        internal float JumpUntil;
        internal int LockedEnemy = -1;
        internal int Combo;
        internal float LeapUntil;
        public readonly NetworkVariable<int> Action = new();
        public readonly NetworkVariable<int> Phase = new(); // 0 ready, 1 defend, 2 reclaim, 3 won, 4 lost
        public readonly NetworkVariable<int> Sector = new();
        public readonly NetworkVariable<int> Defeated = new();
        public readonly NetworkVariable<float> Progress = new();
        public readonly NetworkVariable<int> Command = new();
        public readonly NetworkVariable<float> Cooldown = new();
        public readonly NetworkVariable<float> TimeInBattle = new();
        public NetworkList<Fighter> Units;
        internal Vector3 Move;
        internal int Buttons;
        internal float LastInput, AttackAt, DodgeUntil, SkillAt;
        internal Vector3 Dash;
        internal int Pending;

        void Awake() => Units = new NetworkList<Fighter>();
        public override void OnNetworkSpawn()
        {
            if (Flying) Swan = this;
            else King = this;
            if (IsServer) Position.Value = Flying ? (King ? King.Position.Value : Defense.Start) + new Vector3(2, 2.4f, 0) : Defense.Start;
            Debug.Log($"KINGDOM spawn id={OwnerClientId} local={IsOwner} swan={Flying}");
        }

        public override void OnNetworkDespawn()
        {
            if (King == this) King = null;
            if (Swan == this) Swan = null;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ReadyRpc() => Ready.Value = true;

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void ReplayRpc(int choice, int round)
        {
            if (!King || !Swan || round != King.Round.Value || King.Phase.Value == 0) return;
            if (choice < 0 || choice > 3 || (choice == 3 && King.Phase.Value != 3) || (choice == 1 && King.Phase.Value != 4)) return;
            ReplayVote.Value = choice;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner, Delivery = RpcDelivery.Unreliable)]
        public void SteerRpc(Vector3 move, int buttons)
        {
            if (!float.IsFinite(move.sqrMagnitude)) return;
            if (!Flying) move.y = 0;
            Move = Vector3.ClampMagnitude(move, 1);
            Buttons = buttons & 1;

            LastInput = Time.time;
        }

        [Rpc(SendTo.Server, InvokePermission = RpcInvokePermission.Owner)]
        public void SkillRpc(int buttons)
        {
            Pending |= buttons & 510;
            LastInput = Time.time;
        }

        internal void Animate(int kind) => Action.Value = (Action.Value / 10 + 1) * 10 + kind;
    }

    public struct Fighter : INetworkSerializable, System.IEquatable<Fighter>
    {
        public Vector3 Point;
        public int HP, Type, Sequence;
        public Vector3 Aim;
        public float Impact;
        public float Mark, Next;
        public void NetworkSerialize<T>(BufferSerializer<T> s) where T : IReaderWriter
        {
            s.SerializeValue(ref Point); s.SerializeValue(ref Type); s.SerializeValue(ref Sequence); s.SerializeValue(ref Aim); s.SerializeValue(ref Impact);
            s.SerializeValue(ref HP);
            s.SerializeValue(ref Mark);
            s.SerializeValue(ref Next);
        }
        public bool Equals(Fighter f) => Point.Equals(f.Point) && Type == f.Type && Sequence == f.Sequence && Aim.Equals(f.Aim) && Impact == f.Impact && HP == f.HP && Mark == f.Mark && Next == f.Next;
    }
}

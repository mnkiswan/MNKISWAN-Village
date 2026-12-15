namespace Unity.BossRoom.ConnectionManagement
{
    /// <summary>
    /// Base class representing an online connection state.
    /// </summary>
    abstract class OnlineState : ConnectionState
    {
        // HostingState sends JSON. Transport errors and unexpected shutdowns can be plain text.
        protected static bool TryGetDisconnectStatus(string reason, out ConnectStatus status)
        {
            status = ConnectStatus.Undefined;
            if (string.IsNullOrEmpty(reason) || reason[0] != '{')
            {
                return false;
            }

            try
            {
                status = UnityEngine.JsonUtility.FromJson<ConnectStatus>(reason);
                return status != ConnectStatus.Undefined && System.Enum.IsDefined(typeof(ConnectStatus), status);
            }
            catch (System.ArgumentException)
            {
                return false;
            }
        }

        public override void OnUserRequestedShutdown()
        {
            // This behaviour will be the same for every online state
            m_ConnectStatusPublisher.Publish(ConnectStatus.UserRequestedDisconnect);
            m_ConnectionManager.ChangeState(m_ConnectionManager.m_Offline);
        }

        public override void OnTransportFailure()
        {
            // This behaviour will be the same for every online state
            m_ConnectionManager.ChangeState(m_ConnectionManager.m_Offline);
        }
    }
}

using System;
using System.Collections.Generic;
using System.Reflection;

namespace Oathx.Rpc
{
    /// <summary>Dispatch serialized RPC requests to an explicitly owned local server.</summary>
    public sealed class XLocalSession : XNetSession
    {
        /// <summary>Server whose public offline handlers receive deserialized requests.</summary>
        private readonly object server;

        /// <summary>Session-owned handlers keyed by the original protocol name hash.</summary>
        private readonly Dictionary<int, MethodInfo> methods = new Dictionary<int, MethodInfo>();

        /// <summary>Main thread responsible for local HTTP callbacks and server updates.</summary>
        private readonly int ownerThread = System.Threading.Thread.CurrentThread.ManagedThreadId;

        /// <summary>Whether this local session accepts requests.</summary>
        private volatile bool connected = true;

        /// <summary>Discover public offline handlers without registering global callbacks.</summary>
        /// <param name="owner">Local server implementation responsible for worker scheduling.</param>
        public XLocalSession(object owner)
        {
            server = owner;
            Type = XRpcType.Local;
            var handlers = owner.GetType().GetMethods(BindingFlags.Public | BindingFlags.Instance
                | BindingFlags.Static | BindingFlags.FlattenHierarchy);
            foreach (var handler in handlers)
            {
                if (!handler.IsDefined(typeof(RpcOfflineCallLocal), true))
                    continue;

                if (handler.ContainsGenericParameters)
                    throw new NotSupportedException($"Offline RPC handler cannot be generic: {handler.Name}.");

                var hash = XNetUtility.HashString(handler.Name);
                if (methods.ContainsKey(hash))
                    throw new InvalidOperationException($"Duplicate offline RPC handler hash: {handler.Name}.");

                methods.Add(hash, handler);
            }
        }

        /// <summary>Stop accepting requests; the server owner manages its own lifetime.</summary>
        public override void Disconnect()
        {
            Close();
        }

        /// <summary>Take packet ownership, deserialize and invoke synchronously, then always recycle it.</summary>
        /// <param name="packet">Owned request packet; callers must not reuse or recycle it afterward.</param>
        public override void SendPacket(XNetPacket packet)
        {
            try
            {
                if (!connected)
                    throw new InvalidOperationException("The local RPC session is closed.");

                var name = XNetRpc.GetProtocolNameByHash(packet.Type);
                MethodInfo handler = null;
                foreach (var candidate in methods.Values)
                {
                    if (StringComparer.Ordinal.Equals(candidate.Name, name))
                    {
                        handler = candidate;
                        break;
                    }
                }
                if (handler == null && !methods.TryGetValue(packet.Type, out handler))
                    throw new MissingMethodException($"Offline RPC handler is not registered: {packet.Type}.");

                packet.Finish();
                var parameters = handler.GetParameters();
                var types = new System.Type[parameters.Length];
                for (var index = 0; index < parameters.Length; index++)
                    types[index] = parameters[index].ParameterType;

                var arguments = XNetUtility.Deserialize(packet, types);
                handler.Invoke(server, arguments);
            }
            finally
            {
                XNetPacketPool.Recycle(packet);
            }
        }

        /// <summary>Serialize and transfer a hashed request to this session.</summary>
        /// <param name="hash">Original protocol method hash.</param>
        /// <param name="args">Arguments serialized by the active parser.</param>
        public override void Send(int hash, params object[] args)
        {
            SendPacket(XNetUtility.Serialize(Type, hash, args));
        }

        /// <summary>Serialize and transfer a named request to this session.</summary>
        /// <param name="name">Original protocol method name.</param>
        /// <param name="args">Arguments serialized by the active parser.</param>
        public override void Send(string name, params object[] args)
        {
            Send(XNetUtility.HashString(name), args);
        }

        /// <summary>Decode an HTTP request body and attach an in-process completion callback.</summary>
        /// <typeparam name="T">Response body type declared by the HTTP protocol.</typeparam>
        /// <param name="name">Exact public offline handler name.</param>
        /// <param name="body">Serializable request body, excluding callback control flow.</param>
        /// <param name="complete">Owner-thread response delivery owned by the original HTTP caller.</param>
        /// <param name="allowDirectReply">Allow a body-only handler to post its reply through the RPC receive queue.</param>
        /// <returns>True after the handler accepts the decoded request.</returns>
        public bool Post<T>(string name, object body, Action<int, T> complete, bool allowDirectReply = false)
        {
            RequireOwnerThread();
            if (!connected)
            {
                throw new InvalidOperationException("The local RPC session is closed.");
            }

            if (!methods.TryGetValue(XNetUtility.HashString(name), out var handler) || handler.Name != name)
            {
                throw new MissingMethodException($"Offline HTTP handler is not registered: {name}.");
            }

            var parameters = handler.GetParameters();
            var direct = parameters.Length == 1 && allowDirectReply;
            if (handler.ReturnType != typeof(void) || (!direct && parameters.Length != 2)
                || parameters[0].ParameterType.IsByRef || parameters[0].ParameterType.IsPointer
                || typeof(Delegate).IsAssignableFrom(parameters[0].ParameterType)
                || (!direct && parameters[1].ParameterType != typeof(Action<int, T>)))
            {
                throw new NotSupportedException($"Offline HTTP handler requires void {name}(body, Action<int, T>).");
            }

            if (body is Delegate || (body != null && !parameters[0].ParameterType.IsInstanceOfType(body)))
            {
                throw new ArgumentException("The HTTP body does not match the offline request schema.", nameof(body));
            }

            object detachedBody;
            var packet = XNetUtility.Serialize(XRpcType.Http, name, body);
            try
            {
                packet.Finish();
                detachedBody = XNetUtility.Deserialize(packet, new[] { parameters[0].ParameterType })[0];
            }
            finally
            {
                XNetPacketPool.Recycle(packet);
            }

            if (direct)
            {
                handler.Invoke(server, new object[] { detachedBody });
                return true;
            }

            bool completed = false;
            Action<int, T> callback = (code, data) =>
            {
                if (!connected)
                {
                    return;
                }

                RequireOwnerThread();
                if (completed)
                {
                    return;
                }

                completed = true;
                complete?.Invoke(code, data);
            };
            handler.Invoke(server, new object[] { detachedBody, callback });

            return true;
        }

        /// <summary>Transfer a response packet to the original client receive queue.</summary>
        /// <param name="packet">Response whose ownership transfers to the receive queue.</param>
        public override void PostPacket(XNetPacket packet)
        {
            XNetMessageQueue.PostPacket(packet);
        }

        /// <summary>Release session-owned handler registrations.</summary>
        public override void Close()
        {
            connected = false;
            methods.Clear();
        }

        /// <summary>Report whether local requests can be accepted.</summary>
        /// <returns>True until this session is disconnected or closed.</returns>
        public override bool Connected()
        {
            return connected;
        }

        /// <summary>Reject local HTTP dispatch from a worker instead of touching client state.</summary>
        private void RequireOwnerThread()
        {
            if (System.Threading.Thread.CurrentThread.ManagedThreadId != ownerThread)
            {
                throw new InvalidOperationException("Local HTTP requests and callbacks require the session owner thread.");
            }
        }
    }
}

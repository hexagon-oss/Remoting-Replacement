using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using System.Threading;
using Microsoft.Extensions.Logging;

namespace NewRemoting
{
	/// <summary>
	/// Executes code on a remote machine
	/// </summary>
	public interface IRemoteLoaderClient : IDisposable
	{
		/// <summary>
		/// Get the internal <see cref="Client"/> instance, to perform advanced service queries.
		/// </summary>
		Client? RemoteClient
		{
			get;
		}

		/// <summary>
		///     Creates an object in a host process on a remote machine
		/// </summary>
		/// <typeparam name="T">Type of object to create</typeparam>
		/// <param name="parameters">Constructor arguments</param>
		T CreateObject<T>(object[] parameters)
			where T : MarshalByRefObject;

		/// <summary>
		///     Creates an object in a host process on a remote machine
		/// </summary>
		/// <typeparam name="T">Type of object to create</typeparam>
		T CreateObject<T>()
			where T : MarshalByRefObject;

		/// <summary>
		/// Connects the remote loader to the remote system;
		/// </summary>
		/// <param name="cancellationToken">Abort token for connection attempt</param>
		/// <param name="clientConnectionLogger">A logger for logging all communication activities. Use for debugging only, as it has a
		/// performance penalty</param>
		/// <exception cref="RemotingException">Thrown if connection to remote loader fails</exception>
		void Connect(CancellationToken cancellationToken, ILogger clientConnectionLogger);

		/// <summary>
		/// Connects the remote loader to the remote system;
		/// </summary>
		/// <param name="cancellationToken">Abort token for connection attempt</param>
		/// <param name="extraSurrogates">A list of extra converters</param>
		/// <param name="clientConnectionLogger">A logger for logging all communication activities. Use for debugging only, as it has a
		/// performance penalty</param>
		/// <exception cref="RemotingException">Thrown if connection to remote loader fails</exception>
		void Connect(CancellationToken cancellationToken, IList<JsonConverter> extraSurrogates, ILogger clientConnectionLogger);

		/// <summary>
		/// Connects the remote loader to the remote system; Fails if an instance already exists.
		/// The instance existence check is done on the remotingServer application name.
		/// </summary>
		/// <param name="checkExistingInstance">If true a check of existing process with same name is done on the remote host</param>
		/// <param name="cancellationToken">Abort token for connection attempt</param>
		/// <param name="extraSurrogates">A set of extra converters</param>
		/// <param name="clientConnectionLogger">A logger for logging all communication activities. Use for debugging only, as it has a
		/// performance penalty</param>
		/// <returns>Return true if a new instance of the remoting server is launched, false if an instance already exists</returns>
		/// <exception cref="RemotingException">Thrown if connection to remote loader fails. Or if the remote command to get the running process fails</exception>
		/// <exception cref="OperationCanceledException">Thrown if timeout occurs or cancellation</exception>
		bool Connect(bool checkExistingInstance, CancellationToken cancellationToken, IList<JsonConverter> extraSurrogates, ILogger clientConnectionLogger);

		/// <summary>
		/// Creates an object in a host process on a remote machine.
		/// Provides mocking ability.
		/// </summary>
		/// <typeparam name="TCreate">Concrete type of object to create</typeparam>
		/// <typeparam name="TReturn">Return type, may be an interface</typeparam>
		/// <param name="parameters">Constructor arguments</param>
		TReturn CreateObject<TCreate, TReturn>(object[] parameters)
			where TCreate : MarshalByRefObject, TReturn
			where TReturn : class;

		/// <summary>
		/// Creates an object in a host process on a remote machine.
		/// Provides mocking ability.
		/// </summary>
		/// <typeparam name="TCreate">Concrete type of object to create</typeparam>
		/// <typeparam name="TReturn">Return type, may be an interface</typeparam>
		TReturn CreateObject<TCreate, TReturn>()
			where TCreate : MarshalByRefObject, TReturn
			where TReturn : class;

		/// <summary>
		/// Retrieve a registered instance of the given type
		/// </summary>
		/// <typeparam name="T">Type to query</typeparam>
		/// <returns>A reference to an instance of the type from the remote service registry, or null if no
		/// such instance exists</returns>
		T? RequestRemoteInstance<T>()
			where T : class;
	}
}

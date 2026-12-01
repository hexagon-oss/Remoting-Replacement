using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace NewRemoting
{
	/// <summary>
	/// This interface is mainly intended for unit testing serialization in client applications
	/// </summary>
	public interface IInstanceManager
	{
		/// <summary>
		/// Get an actual instance from an object Id
		/// </summary>
		/// <param name="id">The object id</param>
		/// <param name="instance">Returns the object instance (this is normally a real instance and not a proxy, but this is not always true
		/// when transient servers exist)</param>
		/// <returns>True when an object with the given id was found, false otherwise</returns>
		bool TryGetObjectFromId(string id, [NotNullWhen(true)] out object? instance);

		object AddInstance(object instance, string objectId, string? willBeSentTo, Type? originalType, string originalTypeName, bool doThrowOnDuplicate);

		/// <summary>
		/// Gets the instance id for a given object.
		/// </summary>
		bool TryGetObjectId(object instance, [NotNullWhen(true)] out string? instanceId, [NotNullWhen(true)] out string? originalTypeName);

		/// <summary>
		/// Returns the object for a given id
		/// </summary>
		/// <param name="id">The object id</param>
		/// <param name="typeOfCallerName">The type of caller (only used for debugging purposes)</param>
		/// <param name="methodId">The method about to call (only used for debugging)</param>
		/// <param name="obj">The object found.</param>
		/// <returns>True if the instance is a delegate target, false otherwise</returns>
		/// <exception cref="InvalidOperationException">The object didn't exist, and it wasn't a delegate target</exception>
		public bool GetObjectFromId(string id, string typeOfCallerName, string methodId,
			[NotNullWhen(false)] out object? obj);

		/// <summary>
		/// Completely clears this instance. Only to be used for testing purposes
		/// </summary>
		/// <param name="fullyClear">Pass in true</param>
		void Clear(bool fullyClear);

		string RegisterRealObjectAndGetId(object instance, string willBeSentTo);

		/// <summary>
		/// Returns a registered object or creates a proxy for a remote object.
		/// Creating a proxy requires a resolvable concrete type or an expected interface type with known interfaces.
		/// A reference to an already registered object may omit the type information.
		/// </summary>
		public object CreateOrGetProxyForObjectId(bool canAttemptToInstantiate,
			Type? typeOfArgument, string typeName, string objectId, List<string>? knownInterfaceNames);
	}
}

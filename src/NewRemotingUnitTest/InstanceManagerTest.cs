using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Castle.DynamicProxy;
using Microsoft.Extensions.Logging;
using Moq;
using NewRemoting;
using NUnit.Framework;
using SampleServerClasses;

namespace NewRemotingUnitTest
{
	[TestFixture]
	[NonParallelizable]
	internal class InstanceManagerTest
	{
		private InstanceManager _instanceManager;

		[SetUp]
		public void SetUp()
		{
			_instanceManager = new InstanceManager(new ProxyGenerator(), Mock.Of<ILogger>());
			_instanceManager.Clear(true);
		}

		[TearDown]
		public void TearDown()
		{
			_instanceManager.Clear(true);
			_instanceManager.Dispose();
		}

		[Test]
		public void Initialization()
		{
			Assert.That(_instanceManager.ProcessIdentifier, Is.Not.Null);
			Assert.That(_instanceManager.ProxyGenerator, Is.Not.Null);
		}

		[Test]
		public void Create()
		{
			var myInstance = new MarshallableClass();
			string name1 = _instanceManager.RegisterRealObjectAndGetId(myInstance, "1");
			string name2 = _instanceManager.RegisterRealObjectAndGetId(myInstance, "1");
			Assert.That(name2, Is.EqualTo(name1));

			bool wasDelegateTarget = _instanceManager.GetObjectFromId(name1, "type1", "method1", out object? myInstance2);
			Assert.That(ReferenceEquals(myInstance, myInstance2));
			Assert.That(!wasDelegateTarget);
		}

		[Test]
		public void InstanceIsNotRemovedWhenAnotherGuyStillHasReference()
		{
			var myInstance = new MarshallableClass();
			string name1 = _instanceManager.RegisterRealObjectAndGetId(myInstance, "1");
			string name2 = _instanceManager.RegisterRealObjectAndGetId(myInstance, "2");
			Assert.That(name2, Is.EqualTo(name1));

			_instanceManager.Remove(name1, "1", false);
			bool wasDelegateTarget = _instanceManager.GetObjectFromId(name2, "type1", "method1", out object? myInstance2);
			Assert.That(ReferenceEquals(myInstance, myInstance2));
			Assert.That(wasDelegateTarget, Is.False);
		}

		[Test]
		public void AddInstanceFromDifferentClients()
		{
			var myInstance = new MarshallableClass();
			var myInstanceId = _instanceManager.ProcessIdentifier + "id";
			_instanceManager.AddInstance(myInstance, myInstanceId, "1", typeof(MarshallableClass), typeof(MarshallableClass).AssemblyQualifiedName!, true);
#pragma warning disable CS0618
			var ii = _instanceManager.QueryInstanceInfo(myInstanceId);
#pragma warning restore CS0618
			Assert.That(ii.ReferenceBitVector, Is.EqualTo(1));
			Assert.That(!ii.IsReleased);
			_instanceManager.AddInstance(myInstance, myInstanceId, "2", typeof(MarshallableClass), typeof(MarshallableClass).AssemblyQualifiedName!, true);
#pragma warning disable CS0618
			ii = _instanceManager.QueryInstanceInfo(myInstanceId);
#pragma warning restore CS0618
			Assert.That(ii.ReferenceBitVector, Is.EqualTo(3));
			Assert.That(!ii.IsReleased);
		}

		[Test]
		public void ProxyRequiresAResolvedOrExpectedType()
		{
			using var stream = new MemoryStream();
			AddInterceptor(stream);
			var interfaces = new List<string> { typeof(IDisposable).AssemblyQualifiedName! };

			var error = Assert.Throws<RemotingException>(() => _instanceManager.CreateOrGetProxyForObjectId(null, true, null, string.Empty, "remote/1", interfaces));
			Assert.That(error!.Message, Is.EqualTo("Unknown type found in argument stream"));
		}

		[Test]
		public void KnownInterfaceCreatesProxyWhenConcreteTypeIsMissing()
		{
			using var stream = new MemoryStream();
			AddInterceptor(stream);
			var interfaces = new List<string> { typeof(IDisposable).AssemblyQualifiedName! };

			var proxy = _instanceManager.CreateOrGetProxyForObjectId(null, true, typeof(IDisposable), string.Empty, "remote/2", interfaces);

			Assert.That(proxy, Is.InstanceOf<IDisposable>());
			Assert.That(_instanceManager.TryGetObjectFromId("remote/2", out var registered), Is.True);
			Assert.That(registered, Is.SameAs(proxy));
		}

		[Test]
		public void ConcreteTypeCreatesProxyWithoutExpectedTypeOrInterfaceList()
		{
			using var stream = new MemoryStream();
			AddInterceptor(stream);
			var type = typeof(MarshallableClass);

			var proxy = _instanceManager.CreateOrGetProxyForObjectId(null, true, null, type.AssemblyQualifiedName!, "remote/4", null);

			Assert.That(proxy, Is.InstanceOf<MarshallableClass>());
			Assert.That(_instanceManager.TryGetObjectFromId("remote/4", out var registered), Is.True);
			Assert.That(registered, Is.SameAs(proxy));
		}

		[Test]
		public void ExistingReferenceDoesNotRequireTypeInformation()
		{
			using var stream = new MemoryStream();
			AddInterceptor(stream);
			var instance = new MarshallableClass();
			var id = _instanceManager.RegisterRealObjectAndGetId(instance, "remote");

			var result = _instanceManager.CreateOrGetProxyForObjectId(null, true, null, string.Empty, id, null);

			Assert.That(result, Is.SameAs(instance));
		}

		[Test]
		public void MissingConcreteTypeRequiresExpectedInterface()
		{
			using var stream = new MemoryStream();
			AddInterceptor(stream);
			var interfaces = new List<string> { typeof(IDisposable).AssemblyQualifiedName! };

			var error = Assert.Throws<RemotingException>(() => _instanceManager.CreateOrGetProxyForObjectId(null, true, typeof(object), string.Empty, "remote/3", interfaces));
			Assert.That(error!.Message, Does.Contain("expected interface type"));
		}

		private void AddInterceptor(Stream stream)
		{
			var logger = Mock.Of<ILogger>();
			var handler = new MessageHandler(_instanceManager, new FormatterFactory(_instanceManager), logger);
			_instanceManager.AddInterceptor(new ClientSideInterceptor("", _instanceManager.ProcessIdentifier, true, new ConnectionSettings(), stream, handler, logger));
		}

		[Test]
		public void AddInstanceMultipleTimes()
		{
			var myInstance = new MarshallableClass("Instance1");
			_instanceManager.AddInstance(myInstance, "A", "1", myInstance.GetType(), myInstance.GetType().AssemblyQualifiedName!, false);
			var my2ndInstance = new MarshallableClass("Instance2");
			var addedInstance = _instanceManager.AddInstance(my2ndInstance, "A", "1", my2ndInstance.GetType(), my2ndInstance.GetType().AssemblyQualifiedName!, false);
			Assert.That(ReferenceEquals(myInstance, addedInstance));
			Assert.That(!ReferenceEquals(my2ndInstance, addedInstance));

			// If the last argument is true, the same operation throws
			Assert.Throws<InvalidOperationException>(() => _instanceManager.AddInstance(my2ndInstance, "A", "1", my2ndInstance.GetType(), my2ndInstance.GetType().AssemblyQualifiedName!, true));
		}
	}
}

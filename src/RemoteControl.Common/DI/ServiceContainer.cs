using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;

namespace RemoteControl.Common.DI
{
    public sealed class ServiceContainer : IDisposable
    {
        private readonly ConcurrentDictionary<Type, Registration> _registrations =
            new ConcurrentDictionary<Type, Registration>();

        private readonly ConcurrentDictionary<Type, object> _singletons =
            new ConcurrentDictionary<Type, object>();

        private readonly List<IDisposable> _disposables = new List<IDisposable>();
        private readonly object _disposeLock = new object();
        private bool _disposed;

        public ServiceContainer Register<TService, TImplementation>(Lifetime lifetime = Lifetime.Transient)
            where TImplementation : TService
        {
            return Register(typeof(TService), typeof(TImplementation), lifetime);
        }

        public ServiceContainer Register(Type service, Type implementation, Lifetime lifetime)
        {
            if (service == null) throw new ArgumentNullException("service");
            if (implementation == null) throw new ArgumentNullException("implementation");
            if (implementation.IsAbstract || implementation.IsInterface)
            {
                throw new ArgumentException("Implementation must be a concrete type.", "implementation");
            }

            _registrations[service] = Registration.ForType(implementation, lifetime);
            return this;
        }

        public ServiceContainer RegisterInstance<TService>(TService instance) where TService : class
        {
            if (instance == null) throw new ArgumentNullException("instance");
            _registrations[typeof(TService)] = Registration.ForInstance(instance);
            _singletons[typeof(TService)] = instance;
            TrackDisposable(instance);
            return this;
        }

        public ServiceContainer RegisterFactory<TService>(Func<ServiceContainer, TService> factory,
            Lifetime lifetime = Lifetime.Transient) where TService : class
        {
            if (factory == null) throw new ArgumentNullException("factory");
            _registrations[typeof(TService)] = Registration.ForFactory(c => factory(c), lifetime);
            return this;
        }

        public T Resolve<T>()
        {
            return (T)Resolve(typeof(T));
        }

        public object Resolve(Type service)
        {
            if (service == null) throw new ArgumentNullException("service");

            Registration registration;
            if (!_registrations.TryGetValue(service, out registration))
            {
                throw new InvalidOperationException(
                    "Service is not registered: " + service.FullName);
            }

            if (registration.Lifetime == Lifetime.Singleton)
            {
                return _singletons.GetOrAdd(service, _ => CreateInstance(registration));
            }

            return CreateInstance(registration);
        }

        private object CreateInstance(Registration registration)
        {
            object instance;

            if (registration.Instance != null)
            {
                instance = registration.Instance;
            }
            else if (registration.Factory != null)
            {
                instance = registration.Factory(this);
            }
            else
            {
                instance = Activate(registration.ImplementationType);
            }

            TrackDisposable(instance);
            return instance;
        }

        private object Activate(Type type)
        {
            ConstructorInfo ctor = type.GetConstructors(BindingFlags.Public | BindingFlags.Instance)
                .OrderByDescending(c => c.GetParameters().Length)
                .FirstOrDefault();

            if (ctor == null)
            {
                throw new InvalidOperationException(
                    "No public constructor found for " + type.FullName);
            }

            ParameterInfo[] parameters = ctor.GetParameters();
            object[] args = new object[parameters.Length];
            for (int i = 0; i < parameters.Length; i++)
            {
                args[i] = Resolve(parameters[i].ParameterType);
            }

            return ctor.Invoke(args);
        }

        private void TrackDisposable(object instance)
        {
            IDisposable disposable = instance as IDisposable;
            if (disposable == null || ReferenceEquals(disposable, this)) return;

            lock (_disposeLock)
            {
                if (!_disposables.Contains(disposable))
                {
                    _disposables.Add(disposable);
                }
            }
        }

        public void Dispose()
        {
            lock (_disposeLock)
            {
                if (_disposed) return;
                _disposed = true;

                for (int i = _disposables.Count - 1; i >= 0; i--)
                {
                    try { _disposables[i].Dispose(); }
                    catch { /* swallow on shutdown */ }
                }
                _disposables.Clear();
                _singletons.Clear();
                _registrations.Clear();
            }
        }

        private sealed class Registration
        {
            public Type ImplementationType { get; private set; }
            public object Instance { get; private set; }
            public Func<ServiceContainer, object> Factory { get; private set; }
            public Lifetime Lifetime { get; private set; }

            public static Registration ForType(Type type, Lifetime lifetime)
            {
                return new Registration { ImplementationType = type, Lifetime = lifetime };
            }

            public static Registration ForInstance(object instance)
            {
                return new Registration { Instance = instance, Lifetime = Lifetime.Singleton };
            }

            public static Registration ForFactory(Func<ServiceContainer, object> factory, Lifetime lifetime)
            {
                return new Registration { Factory = factory, Lifetime = lifetime };
            }
        }
    }
}

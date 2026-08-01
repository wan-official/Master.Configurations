using Master.Configuration.Abstractions;

namespace Master.Configuration.Core
{
    /// <summary>
    /// 表示对配置变更事件的一次订阅。
    /// 实现 <see cref="IDisposable"/> 接口，当不再需要监听配置变更时，
    /// 调用 <see cref="Dispose"/> 即可将对应的回调委托从
    /// <see cref="ConfigurationService"/> 中移除，从而取消订阅，
    /// 避免内存泄漏或委托被重复触发。
    /// </summary>
    internal sealed class ConfigChangedSubscription : IDisposable
    {
        /// <summary>
        /// 拥有该订阅的配置服务实例。
        /// 释放订阅时，需要通过该实例将委托从其内部订阅列表中移除。
        /// </summary>
        private readonly IConfigurationService _owner;

        /// <summary>
        /// 订阅所对应的配置类型，用于标识该订阅关注的是哪一种配置对象的变更事件。
        /// </summary>
        private readonly Type _type;

        /// <summary>
        /// 订阅时注册的回调委托。
        /// 当对应类型的配置发生变更时会被调用；
        /// 释放订阅时，需要根据类型和委托本身在服务中定位并移除该回调。
        /// </summary>
        private readonly object _delegate;

        /// <summary>
        /// 标记该订阅是否已经被释放。
        /// 用于保证 <see cref="Dispose"/> 方法的幂等性，防止重复调用导致多次移除。
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 初始化 <see cref="ConfigChangedSubscription"/> 类的新实例。
        /// </summary>
        /// <param name="owner">拥有该订阅的配置服务实例，用于取消订阅时移除委托。</param>
        /// <param name="type">订阅所对应的配置类型。</param>
        /// <param name="delegate">订阅时注册的回调委托。</param>
        internal ConfigChangedSubscription(
            IConfigurationService owner,
            Type type,
            object @delegate)
        {
            _owner = owner;
            _type = type;
            _delegate = @delegate;
        }

        /// <summary>
        /// 释放当前订阅：将对应的回调委托从 <see cref="ConfigurationService"/> 中移除，
        /// 取消对该配置类型变更事件的监听。
        /// 支持多次调用，只有第一次调用会真正执行移除操作，后续调用将被忽略。
        /// </summary>
        public void Dispose()
        {
            // 已释放过则直接返回，避免重复移除
            if (_disposed)
                return;

            // 标记为已释放，保证方法的幂等性
            _disposed = true;

            // 从配置服务中移除当前类型与委托的绑定关系，取消对配置变更的监听
            _owner.Remove(_type, _delegate);
        }
    }
}

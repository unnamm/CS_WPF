using Microsoft.Extensions.DependencyInjection;
using System.Windows;
using System.Windows.Controls;
using UI.Container;
using Wpf.Ui.Controls;

namespace Starter
{
    internal static class ServiceCollectionExtensions
    {
        /// <summary>
        /// regist View and ViewModel, auto connect datacontext
        /// </summary>
        public static IServiceCollection AddSingletonViewModel<TView, TViewModel>(this IServiceCollection services)
            where TView : FrameworkElement where TViewModel : class
        {
            services.AddSingleton<TViewModel>();
            services.AddSingleton(sp =>
            {
                var view = ActivatorUtilities.CreateInstance<TView>(sp);
                view.DataContext = sp.GetRequiredService<TViewModel>();
                return view;
            });
            return services;
        }

        /// <summary>
        /// regist Page and ViewModel, add to navigation menu (menu order = regist order)
        /// </summary>
        public static IServiceCollection AddMenuPage<TPage, TViewModel>(this IServiceCollection services, MenuContainer menu, SymbolRegular icon, bool isLoginMenu = false)
            where TPage : Page where TViewModel : class
        {
            menu.AddMenu<TPage>(icon, isLoginMenu);
            return services.AddSingletonViewModel<TPage, TViewModel>();
        }
    }
}

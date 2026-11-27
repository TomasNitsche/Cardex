using Cardex.Application.Interfaces.Services;
using Cardex.Application.Services;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Cardex.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddScoped<RequestAccessService>();
        services.AddScoped<SignInPolicy>();
        services.AddScoped<ICardRequestService, CardRequestService>();
        services.AddScoped<ILookupService, LookupService>();
        services.AddScoped<IUserAdminService, UserAdminService>();
        services.AddScoped<IUserProvisioningService, UserProvisioningService>();
        services.AddScoped<ISignInService, SignInService>();
        services.AddScoped<IAllowedDomainService, AllowedDomainService>();
        return services;
    }
}

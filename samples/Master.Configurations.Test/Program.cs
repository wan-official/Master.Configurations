using Master.Configuration.Abstractions;
using Master.Configuration.Core;
using Master.Configuration.Json;
using Master.Configurations.Test.Models;
using Microsoft.Extensions.DependencyInjection;

//使用DI
var services = new ServiceCollection();


JsonConfigurationStoreOption options = new JsonConfigurationStoreOption()
{ 
    BaseDirectory=AppDomain.CurrentDomain.BaseDirectory
};
services.AddMasterJsonConfigurationServices("json", options);
var serviceProvider = services.BuildServiceProvider();

var configurationService=serviceProvider.GetRequiredKeyedService<IConfigurationService>("json");
var option=configurationService.Get<TestOption>();
var monitorItem= configurationService.OnChange<TestOption>(op => Console.WriteLine($"配置变更:Name={op.Name},Value={op.Value}"));
configurationService.Save<TestOption>(op=>op.Name = "NewName");
Console.ReadKey();
monitorItem.Dispose();


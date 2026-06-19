# Migrates an existing Company Communicator deployment to .NET 10.
#
# For the three Function apps this performs TWO changes that MUST be applied together:
#   1. netFrameworkVersion -> v10.0
#   2. FUNCTIONS_WORKER_RUNTIME -> dotnet-isolated   (the in-process model caps at .NET 8)
# Applying only one leaves the app in an error state (the deployed isolated-worker
# payload won't match the configured runtime).
#
# RECOMMENDED: run this against a *staging deployment slot*, confirm the app is healthy,
# then swap to production. A direct in-place update briefly puts production into the
# error state described above. See:
# https://learn.microsoft.com/azure/azure-functions/migrate-dotnet-to-isolated-model#update-your-function-app-in-azure

function UpdateAzureFunctions {
    param(
        [Parameter(Mandatory = $true)] [string] $subscriptionId,
        [Parameter(Mandatory = $true)] [string] $resourceGroupName,
        [Parameter(Mandatory = $true)] [string] $baseResourceName
    )

    try{
        $prepFunctionName = $baseResourceName + "-prep-function"
        $sendFunctionName = $baseResourceName + "-function"
        $dataFunctionName = $baseResourceName + "-data-function"

        Write-Host "Please login with your Azure subscription account"
        az login
        az account set -s $subscriptionId
        Write-Host "Successfully logged in to Azure Subscription " -ForegroundColor Green

        foreach ($functionName in @($prepFunctionName, $sendFunctionName, $dataFunctionName)) {
            Write-Host "****************************************************************************************************************************************************************************************************************************"
            Write-Host "Updating function to .NET 10 isolated : $functionName"
            # Both settings are applied together to avoid the runtime/payload mismatch error state.
            az functionapp config set --net-framework-version v10.0 -n $functionName -g $resourceGroupName
            az functionapp config appsettings set -n $functionName -g $resourceGroupName --settings FUNCTIONS_WORKER_RUNTIME=dotnet-isolated
            Write-Host "Completed updating function to .NET 10 isolated : $functionName" -ForegroundColor Green
        }
}
catch {
        $errorMessage = $_.Exception.Message
        Write-Host "Failed to update the Azure functions. Error message: $errorMessage" -ForegroundColor Red
    }
}


function UpdateAzureAppService {
    param(
        [Parameter(Mandatory = $true)] [string] $resourceGroupName,
        [Parameter(Mandatory = $true)] [string] $baseResourceName
    )

    try{

        Write-Host "****************************************************************************************************************************************************************************************************************************"
        Write-Host "Updating app service to .NET 10 $baseResourceName"
        az webapp config set --net-framework-version v10.0 -n $baseResourceName -g $resourceGroupName
        Write-Host "Completed updating app service to .NET 10 $baseResourceName" -ForegroundColor Green
}
catch {
        $errorMessage = $_.Exception.Message
        Write-Host "Failed to update the app service $baseResourceName. Error message: $errorMessage" -ForegroundColor Red
    }
}

$subscriptionId = Read-Host "Please enter the subscription id of the resources where Company Communicator deployed"
$resourceGroupName = Read-Host "Please enter the resource group name"
$baseResourceName = Read-Host "Please enter the base resource name used"

UpdateAzureFunctions -subscriptionId $subscriptionId -resourceGroupName $resourceGroupName -baseResourceName $baseResourceName
UpdateAzureAppService -resourceGroupName $resourceGroupName -baseResourceName $baseResourceName

@{
    Standard = @('CSharp', 'TypeScript')
    CSharp = @{
        Solution = 'Kizamu.Blazor.slnx'
        RestoreTools = $true
        TestArgs = @('--filter-not-trait', 'Category=Integration')
    }
    TypeScript = @{ NodeVersion = '24.18.0' }
    VisualStudio = @{ Workload = 'Microsoft.VisualStudio.Workload.NetWeb' }
    Editor = 'Kizamu.code-workspace'
}

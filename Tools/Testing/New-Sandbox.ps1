#requires -Version 7.4
# Run from any working directory. The only pipeline output is the new project path.
[CmdletBinding()]
param()

$ErrorActionPreference = 'Stop'
$source = (Get-Item -LiteralPath "$PSScriptRoot/../..").FullName
$target = Join-Path ([IO.Path]::GetTempPath()) ('BrownHoodTests-' + [guid]::NewGuid().ToString('N'))
if ($target.StartsWith($source + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Choose a system TEMP directory outside the checkout.'
}

$version = Get-Content -LiteralPath "$source/ProjectSettings/ProjectVersion.txt" -TotalCount 1
if ($version -ne 'm_EditorVersion: 6000.4.0f1') { throw 'Expected Unity 6000.4.0f1.' }
$manifest = (Get-Content -LiteralPath "$source/Packages/manifest.json" -Raw | ConvertFrom-Json -AsHashtable).dependencies
$packages = [ordered]@{}
foreach ($id in @(
    'com.unity.inputsystem', 'com.unity.test-framework', 'com.unity.ugui', 'com.unity.modules.animation',
    'com.unity.modules.audio', 'com.unity.modules.physics', 'com.unity.modules.physics2d',
    'com.unity.modules.particlesystem', 'com.unity.modules.imgui', 'com.unity.modules.ui',
    'com.unity.modules.uielements'
)) {
    if ($manifest[$id] -notmatch '^\d+\.\d+\.\d+$') { throw "Review the package version for $id." }
    $packages[$id] = $manifest[$id]
}

$gameScripts = @(
    'HostLifecycle',
    'Advertising/IRewardedAdProvider', 'Advertising/RewardedAdProviders', 'Advertising/AdMobRewardedAdProvider',
    'Advertising/RewardTransaction', 'Advertising/PlaygamaRewardedAdProvider',
    'AudioManager/AudioManager', 'Config/ConfigData', 'GameManager/GameManager', 'UI/UIController',
    'Player/PlayerHealthController', 'Player/PlayerMovementController', 'Player/JoystickController', 'Player/DesktopInputController',
    'Player/Weapons/IDamageable', 'Player/Weapons/ShotModeController', 'Player/Weapons/Sword/SwordController',
    'Player/Weapons/Spear/SpearController', 'Player/Weapons/Bow/BowController',
    'Player/Weapons/Spear/ThrowSpearController', 'Player/Weapons/Bow/ArrowController',
    'Enemies/Spider/SpiderController', 'Enemies/Boar/BoarController', 'Enemies/Bee/BeeController',
    'Enemies/Bat/BatController', 'Environment Objects/CheckPoint/CheckPointController',
    'Environment Objects/Collectable Objects/ObjectCollectionManager',
    'Environment Objects/TrainingDummy/DumyController', 'Environment Objects/Collectable Objects/Box/BoxController'
)
$testFiles = @(
    'EditMode/GameplayCharacterizationTests.cs', 'EditMode/EconomyHealthCharacterizationTests.cs',
    'EditMode/BrownHood.EditModeTests.asmdef', 'PlayMode/CollectionCheckpointCharacterizationTests.cs',
    'PlayMode/MovementInputCharacterizationTests.cs', 'PlayMode/BrownHood.PlayModeTests.asmdef',
    'Shared/CharacterizationFixture.cs', 'Shared/BrownHood.TestSupport.asmdef'
)
$assets = @(
    foreach ($file in $gameScripts) { "Assets/Scripts/$file.cs" }
    foreach ($file in $testFiles) { "Assets/Tests/$file" }
    'Assets/TextMesh Pro/Resources/TMP Settings.asset'
    'Assets/TextMesh Pro/Shaders/TMP_SDF-Mobile.shader'
    'Assets/TextMesh Pro/Shaders/TMPro_Properties.cginc'
    'Assets/TextMesh Pro/Fonts/LiberationSans.ttf'
    'Assets/TextMesh Pro/Fonts/LiberationSans - OFL.txt'
)
$files = @(
    foreach ($file in $assets) { $file; "$file.meta" }
    'Assets/Scripts/Advertising.meta'
    'Assets/Tests.meta'
    'Assets/Tests/EditMode.meta'
    'Assets/Tests/PlayMode.meta'
    'Assets/Tests/Shared.meta'
    'ProjectSettings/ProjectVersion.txt'
    'ProjectSettings/TagManager.asset'
    'Tools/Testing/AdBoundary.cs.txt'
    'Tools/Testing/SandboxIdentity.cs.txt'
    'Tools/Testing/RiskFixture.cs.txt'
    'Tools/Testing/GameplayRiskTests.cs.txt'
    'Tools/Testing/RewardRiskTests.cs.txt'
    'Tools/Testing/DesktopInputTests.cs.txt'
    'Tools/Testing/HostLifecycleTests.cs.txt'
    'Tools/Testing/PlaygamaRewardTests.cs.txt'
    'Tools/Testing/PlaygamaBoundary.cs.txt'
)

# Review only the explicit inputs. Scan text for common credential and service-access patterns.
$privateValue = 'ca-app-pub-\d|-----BEGIN (?:[A-Z]+ )*PRIVATE KEY-----|gh[pousr]_[A-Za-z0-9]{20,}|github_pat_[A-Za-z0-9_]{20,}|(?:password|access[_-]?token|client[_-]?secret|api[_-]?key)\s*["'']?\s*[:=]\s*["''][^"'']+["'']'
$externalAccess = 'PlayerPrefs\.|Registry\.|System\.IO\.(?:File|Directory)\b|UnityWebRequest|HttpClient|DllImport|RuntimeInitializeOnLoadMethod'
foreach ($file in $files) {
    $item = Get-Item -LiteralPath (Join-Path $source $file)
    for ($part = $item; $part.FullName -ne $source; $part = Get-Item -LiteralPath (Split-Path -Parent $part.FullName)) {
        if ($part.LinkTarget) { throw "Linked sandbox input: $file" }
    }
    if ($item.Extension -ne '.ttf' -and (Select-String -LiteralPath $item.FullName -Quiet -Pattern $privateValue)) {
        throw "Review the sandbox input for private values: $file"
    }
    if ($item.Extension -eq '.cs' -and (Select-String -LiteralPath $item.FullName -Quiet -Pattern $externalAccess)) {
        throw "Review storage or service access before copying: $file"
    }
}

$null = New-Item -Path $target -ItemType Directory
foreach ($file in $files) {
    $destination = switch ($file) {
        'Tools/Testing/PlaygamaBoundary.cs.txt' { 'Assets/PlaygamaBoundary.cs' }
        'Tools/Testing/AdBoundary.cs.txt' { 'Assets/AdBoundary.cs' }
        'Tools/Testing/SandboxIdentity.cs.txt' { 'Assets/Editor/SandboxIdentity.cs' }
        { $_ -in 'Tools/Testing/RiskFixture.cs.txt','Tools/Testing/GameplayRiskTests.cs.txt','Tools/Testing/RewardRiskTests.cs.txt','Tools/Testing/DesktopInputTests.cs.txt','Tools/Testing/HostLifecycleTests.cs.txt','Tools/Testing/PlaygamaRewardTests.cs.txt' } {
            'Assets/Tests/PlayMode/' + [IO.Path]::GetFileNameWithoutExtension($_)
        }
        default { $file }
    }
    $out = Join-Path $target $destination
    $null = [IO.Directory]::CreateDirectory([IO.Path]::GetDirectoryName($out))
    [IO.File]::Copy((Join-Path $source $file), $out)
}

# Only the disposable Play Mode assembly contains device simulation tests.
$playAssembly = "$target/Assets/Tests/PlayMode/BrownHood.PlayModeTests.asmdef"
$definition = Get-Content -LiteralPath $playAssembly -Raw | ConvertFrom-Json
$definition.references += 'Unity.InputSystem'
$definition | ConvertTo-Json | Set-Content -LiteralPath $playAssembly -Encoding utf8

$null = [IO.Directory]::CreateDirectory("$target/Packages")
@{ dependencies = $packages } | ConvertTo-Json | Set-Content -Encoding utf8 -LiteralPath "$target/Packages/manifest.json"
@'
%YAML 1.1
%TAG !u! tag:unity3d.com,2011:
--- !u!129 &1
PlayerSettings:
  m_ObjectHideFlags: 0
  serializedVersion: 28
  companyName: BrownHoodFixtureLab
  productName: Phase342Offline
  overrideDefaultApplicationIdentifier: 1
  applicationIdentifier:
    Standalone: org.brownhoodfixture.phase342
    Android: org.brownhoodfixture.phase342
  AndroidMinSdkVersion: 25
  activeInputHandler: 2
'@ | Set-Content -Encoding utf8 -LiteralPath "$target/ProjectSettings/ProjectSettings.asset"
# Compile the Android adapter against the offline SDK double, keeping default Editor selection intact.
Set-Content -LiteralPath "$target/Assets/csc.rsp" -Value '-define:BROWN_HOOD_OFFLINE_ADS' -Encoding utf8
# Write last so a partially copied project cannot be selected by the runner.
Set-Content -LiteralPath "$target/.brownhood-test-sandbox" -Value 'Phase342Offline' -Encoding utf8
(Get-Item -LiteralPath $target).FullName

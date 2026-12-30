local jobId = %jobId%
local type = %type%
local format = "PNG"
local x = %x%
local y = %y%
local baseUrl = "http://www.freblx.com"
local userId = %userId%
print(("[%s] Started RenderJob for type '%s' with userId %d ..."):format(jobId, type, userId))



local HttpService = game:GetService('HttpService')
HttpService.HttpEnabled = true

game:GetService("InsertService"):SetAssetUrl(baseUrl .. "/asset/?id=%d")
game:GetService("InsertService"):SetAssetVersionUrl(baseUrl .. "/Asset/?assetversionid=%d")
game:GetService("ContentProvider"):SetBaseUrl(baseUrl)
game:GetService("ScriptContext").ScriptsDisabled = true

local Player = game.Players:CreateLocalPlayer(0)
Player.CharacterAppearance = ("%s/Asset/CharacterFetch.ashx?userId=%d"):format(baseUrl, userId)
print(Player.CharacterAppearance)
Player:LoadCharacter(false)

local character = Player.Character
local head = character:WaitForChild("Head")
local torso = character:WaitForChild("Torso")

character.Animate.Disabled = true
for _, child in pairs(character:GetChildren()) do
	if child:IsA("BasePart") then
		child.Anchored = true
	end
end

game:GetService("RunService"):Run()

local gear = Player.Backpack:GetChildren()[1]
if gear then
	gear.Parent = character
	torso["Right Shoulder"].CurrentAngle = math.rad(90)
end

-- The 2016 head mesh faces opposite the head lookVector. The working headshot
-- camera views that front side; placing the bust camera along lookVector shows
-- the back of a white head, which disappears on the profile page.
local faceDir = -head.CFrame.lookVector
local focus = (head.Position + torso.Position) / 2
local cameraPosition = focus + faceDir * 12 + Vector3.new(0, 0.6, 0)
local Camera = Instance.new("Camera")
Camera.Name = "ThumbnailCamera"
Camera.CameraType = Enum.CameraType.Scriptable
-- 2016 Vector3 has no .p member. CFrame.new accepts the position vectors directly.
Camera.CoordinateFrame = CFrame.new(cameraPosition, focus)
Camera.FieldOfView = 40
Camera.Parent = workspace:GetChildren()[1] or character
workspace.CurrentCamera = Camera

print(("[%s] Rendering ..."):format(jobId))
local result = game:GetService("ThumbnailGenerator"):Click(format, x, y, true)
print(("[%s] Done!"):format(jobId))

return result

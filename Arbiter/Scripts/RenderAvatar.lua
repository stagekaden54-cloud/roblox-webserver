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

-- The working headshot camera is parented to the character and aimed with CFrame.p.
-- RCC uses that ThumbnailCamera only when it is under the model it inspects.
-- The 2016 head faces opposite lookVector, so aim from the front of the head.
local faceDir = -head.CFrame.lookVector
local focus = CFrame.new((head.CFrame.p + torso.CFrame.p) / 2)
local cameraPosition = focus + faceDir * 12 + Vector3.new(0, 0.6, 0)
local Camera = Instance.new("Camera", character)
Camera.Name = "ThumbnailCamera"
Camera.CameraType = Enum.CameraType.Scriptable
Camera.CoordinateFrame = CFrame.new(cameraPosition.p, focus.p)
Camera.FieldOfView = 40
workspace.CurrentCamera = Camera

print(("[%s] Rendering ..."):format(jobId))
local result = game:GetService("ThumbnailGenerator"):Click(format, x, y, true)
print(("[%s] Done!"):format(jobId))

return result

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



game:GetService("RunService"):Run()

Player.Character.Animate.Disabled = true
Player.Character.Torso.Anchored = true

local gear = Player.Backpack:GetChildren()[1]
if gear then
    gear.Parent = Player.Character
    Player.Character.Torso["Right Shoulder"].CurrentAngle = math.rad(90)
end

-- Control camera: this is the setup that last produced a visible bust.
local focus = Player.Character.Torso.CFrame
local Camera = Instance.new("Camera", Player.Character)
Camera.Name = "ThumbnailCamera"
Camera.CameraType = Enum.CameraType.Scriptable
Camera.CoordinateFrame = CFrame.new((focus + focus.lookVector * 12).p, focus.p)
Camera.FieldOfView = 40
workspace.CurrentCamera = Camera

local head = Player.Character:FindFirstChild("Head")
print(("[%s] torso=%s look=%s cam=%s head=%s"):format(
	jobId,
	tostring(focus.p),
	tostring(focus.lookVector),
	tostring(Camera.CoordinateFrame.p),
	head and tostring(head.CFrame.p) or "missing"
))

print(("[%s] Rendering ..."):format(jobId))
local result = game:GetService("ThumbnailGenerator"):Click(format, x, y, true)
print(("[%s] Done!"):format(jobId))

return result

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

-- Use the same front direction as the working headshot camera, pulled back far
-- enough to show the full body.
local head = Player.Character.Head
local torso = Player.Character.Torso
local front = CFrame.Angles(0, -0.2, 0).lookVector.unit
local aim = Vector3.new(
	(head.CFrame.p.x + torso.CFrame.p.x) / 2,
	(head.CFrame.p.y + torso.CFrame.p.y) / 2 - 0.4,
	(head.CFrame.p.z + torso.CFrame.p.z) / 2
)
local camPos = aim + front * 14
local Camera = Instance.new("Camera", Player.Character)
Camera.Name = "ThumbnailCamera"
Camera.CameraType = Enum.CameraType.Scriptable
Camera.CoordinateFrame = CFrame.new(camPos, aim)
Camera.FieldOfView = 50
workspace.CurrentCamera = Camera

local children = workspace:GetChildren()
local childNames = {}
for i = 1, #children do
	childNames[i] = children[i].ClassName .. ":" .. children[i].Name
end
local first = children[1]
local firstCam = first and first:FindFirstChild("ThumbnailCamera")
print(("[%s] children=%s firstCam=%s cam=%s aim=%s"):format(
	jobId,
	table.concat(childNames, ","),
	firstCam and "yes" or "no",
	tostring(Camera.CoordinateFrame.p),
	tostring(aim)
))

print(("[%s] Rendering ..."):format(jobId))
local result = game:GetService("ThumbnailGenerator"):Click(format, x, y, true)
print(("[%s] Done!"):format(jobId))

return result

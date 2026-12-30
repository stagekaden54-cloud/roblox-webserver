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

-- Same front direction as the working headshot camera, pulled back for the full body.
local head = Player.Character.Head
local torso = Player.Character.Torso
local front = CFrame.Angles(0, -0.2, 0).lookVector.unit
local aim = Vector3.new(torso.CFrame.p.x, torso.CFrame.p.y - 0.2, torso.CFrame.p.z)
local camPos = aim + front * 12

-- RCC uses ThumbnailCamera only when it is a child of workspace's first child.
local children = workspace:GetChildren()
local host = children[1] or Player.Character
local childNames = {}
for i = 1, #children do
	childNames[i] = children[i].ClassName .. ":" .. children[i].Name
end

local Camera = Instance.new("Camera", host)
Camera.Name = "ThumbnailCamera"
Camera.CameraType = Enum.CameraType.Scriptable
Camera.CoordinateFrame = CFrame.new(camPos, aim)
Camera.FieldOfView = 52.5
workspace.CurrentCamera = Camera

print(("[%s] fullbody-camera cam=%s aim=%s head=%s look=%s host=%s children=%s"):format(
	jobId,
	tostring(camPos),
	tostring(aim),
	tostring(head.CFrame.p),
	tostring(head.CFrame.lookVector),
	host.ClassName .. ":" .. host.Name,
	table.concat(childNames, ",")
))

print(("[%s] Rendering ..."):format(jobId))
local result = game:GetService("ThumbnailGenerator"):Click(format, x, y, true)
print(("[%s] Done!"):format(jobId))

return result

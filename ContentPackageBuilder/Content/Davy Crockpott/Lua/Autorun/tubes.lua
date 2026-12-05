if CLIENT and Game.IsMultiplayer then return end

__DEBUG__ = true -- enable debug logging (recommended false)

function log(string)
	if __DEBUG__ then
		print(string)
	end
end

function appendTable(list, appendex)
	for item in appendex do
		table.insert(list, item)
	end
end

function recursiveResolve(list)
	local items = {}
	for item in list do
		if item.Prefab.Identifier == "tubestation" then
			table.insert(items, item)
		elseif item.Prefab.Identifier == "tubecentral" then
			appendTable(items, recursiveResolve(item.linkedTo))
		end
	end
	return items
end

Hook.Add("signalReceived.tubestation", "handleSignals", function(signal, connection)
	local obj = connection.Item
	local sig = obj.GetComponentString("SignalCheckComponent")
	local item = obj.GetComponentString("ItemContainer").Inventory.GetItemAt(0)

	if signal.value ~= "0" then
		if connection.Name == "address" then
			obj.GetComponentString("SignalCheckComponent").TargetSignal = signal.value
		elseif connection.Name == "activate" then
			stations = recursiveResolve(obj.linkedTo)
			for target in stations do
				log(target.Name)
				if sig.TargetSignal == target.GetComponentString("SignalCheckComponent").Output then

						local temp_storage = nil
						Entity.Spawner.AddItemToSpawnQueue(ItemPrefab.GetItemPrefab("temp_storage_item"), obj.worldPosition, nil, nil, nil, function(nitem)
							temp_storage = nitem
							temp_storage.GetComponentString("ItemContainer").Inventory.TryPutItem(item, 0, false, false, nil, true, false)
						end)

						target.GetComponentString("ItemContainer").Inventory.Locked = true
						obj.GetComponentString("ItemContainer").Inventory.Locked = true

						Entity.Spawner.AddItemToSpawnQueue(ItemPrefab.GetItemPrefab("sfx_send"), obj.worldPosition)
						Entity.Spawner.AddItemToSpawnQueue(ItemPrefab.GetItemPrefab("sfx_recieve"), target.worldPosition)

						Timer.Wait(function()
							target.GetComponentString("ItemContainer").Inventory.Locked = false
							obj.GetComponentString("ItemContainer").Inventory.Locked = false

							if not target.GetComponentString("ItemContainer").Inventory.CanBePutInSlot(item, 1) then
								ditem = target.GetComponentString("ItemContainer").Inventory.GetItemAt(1)
								ditem.Drop(nil, true, true)
							end

							target.GetComponentString("ItemContainer").Inventory.TryPutItem(item, 1, false, false, nil, true, false)
							target.SendSignal(sig.Output, "address_out")
							Entity.Spawner.AddItemToRemoveQueue(temp_storage) -- race condition? fuck
						end, 2534)
				end
			end
		end
	end
end)

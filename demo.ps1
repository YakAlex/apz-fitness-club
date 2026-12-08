# Демонстрація сценаріїв через HTTP-запити до запущеного API (dotnet run --project src/FitnessClub.WebApi)
param([string]$BaseUrl = 'http://localhost:5090')
$ErrorActionPreference = 'Stop'

function Send($Method, $Path, $Body) {
    $json = $null
    if ($Body) { $json = [Text.Encoding]::UTF8.GetBytes(($Body | ConvertTo-Json)) }
    try {
        $r = Invoke-RestMethod -Uri "$BaseUrl$Path" -Method $Method -ContentType 'application/json; charset=utf-8' -Body $json
        return $r
    } catch {
        $reader = New-Object IO.StreamReader($_.Exception.Response.GetResponseStream(), [Text.Encoding]::UTF8)
        $msg = $reader.ReadToEnd()
        try { $msg = ($msg | ConvertFrom-Json).error } catch { }
        Write-Host "  HTTP $([int]$_.Exception.Response.StatusCode): $msg" -ForegroundColor Yellow
    }
}

Write-Host '1. Реєстрація учасника (Membership)'
$m = Send Post '/api/members' @{ fullName = 'Тарас Шевчук'; email = "taras.$(Get-Random)@example.com" }
Write-Host "  id=$($m.id), активний абонемент: $($m.hasActiveSubscription)"

Write-Host '2. Заняття на завтра на 1 місце (Training)'
$start = (Get-Date).Date.AddDays(1).AddHours(19).ToString('yyyy-MM-ddTHH:mm:ss')
$c = Send Post '/api/classes' @{ title = 'Кросфіт'; coach = 'Андрій Мельник'; startsAt = $start; durationMinutes = 60; capacity = 1 }
Write-Host "  id=$($c.id), вільних місць: $($c.freePlaces)"

Write-Host '3. Запис без абонемента -> очікуємо 400'
Send Post "/api/classes/$($c.id)/bookings" @{ memberId = $m.id } | Out-Null

Write-Host '4. Невідомий тип абонемента -> очікуємо 400 (перелік типів дає каталог)'
Send Post "/api/members/$($m.id)/subscriptions" @{ plan = 'Weekly' } | Out-Null

Write-Host '5. Оформлення місячного абонемента'
$m = Send Post "/api/members/$($m.id)/subscriptions" @{ plan = 'Monthly' }
Write-Host "  абонемент: $($m.subscriptions[0].plan) $($m.subscriptions[0].startDate) - $($m.subscriptions[0].endDate), чинний до: $($m.activeUntil)"

Write-Host '6. Запис з абонементом -> успіх'
$b = Send Post "/api/classes/$($c.id)/bookings" @{ memberId = $m.id }
Write-Host "  заняття: $($b.classTitle), вільних місць: $($b.classFreePlaces), учасник: $($b.memberId)"

Write-Host '7. Повторний запис -> очікуємо 400'
Send Post "/api/classes/$($c.id)/bookings" @{ memberId = $m.id } | Out-Null

Write-Host '8. Абонемент, що перетинається з чинним -> очікуємо 400'
Send Post "/api/members/$($m.id)/subscriptions" @{ plan = 'Annual' } | Out-Null

Write-Host '9. Повторна реєстрація з тією ж поштою -> очікуємо 409'
Send Post '/api/members' @{ fullName = 'Інший Тарас'; email = $m.email } | Out-Null

Write-Host '10. Неіснуюче заняття -> очікуємо 404'
Send Get "/api/classes/$([guid]::NewGuid())" | Out-Null

Write-Host '11. Скасування запису'
$c = Send Delete "/api/classes/$($c.id)/bookings/$($m.id)"
Write-Host "  вільних місць: $($c.freePlaces), записів: $(@($c.bookings).Count)"

Write-Host '12. Сповіщення учасника (створені обробниками подій)'
Send Get "/api/members/$($m.id)/notifications" | ForEach-Object { Write-Host "  - $($_.text)" }

Write-Host '13. Рядок списку учасників (окремий DTO: без пошти та історії абонементів)'
$row = Send Get '/api/members' | Where-Object { $_.id -eq $m.id }
Write-Host "  поля: $($row.PSObject.Properties.Name -join ', ')"

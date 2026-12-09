# Демонстрація сценаріїв через HTTP-запити до запущеного API (dotnet run --project src/FitnessClub.WebApi)
# Для кроків 16-19 має працювати Memcached на 127.0.0.1:11211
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
        $errors = $null
        try {
            $j = $msg | ConvertFrom-Json
            if ($j.errors) { $msg = $j.title; $errors = $j.errors.PSObject.Properties } else { $msg = $j.error }
        } catch { }
        Write-Host "  HTTP $([int]$_.Exception.Response.StatusCode): $msg" -ForegroundColor Yellow
        foreach ($e in $errors) { Write-Host "    $($e.Name): $($e.Value -join ' ')" -ForegroundColor Yellow }
    }
}

# Читає запис прямо з Memcached мета-командою mg: залишок TTL і значення
function Show-Cache($Key) {
    $tcp = New-Object Net.Sockets.TcpClient('127.0.0.1', 11211)
    $stream = $tcp.GetStream()
    $cmd = [Text.Encoding]::ASCII.GetBytes("mg $Key t v`r`n")
    $stream.Write($cmd, 0, $cmd.Length)
    $reader = New-Object IO.StreamReader($stream, [Text.Encoding]::UTF8)
    $head = $reader.ReadLine() # "VA <розмір> t<секунд>" або "EN", якщо ключа немає
    $name = $Key -replace '([0-9a-f]{8})-[0-9a-f-]{27}', '$1...' # скорочений id для виводу
    $text = "$name - немає"
    if ($head.StartsWith('VA')) {
        $value = $reader.ReadLine() | ConvertFrom-Json
        $data = if ($value -is [array]) { "занять: $($value.Count)" } else { "FreePlaces=$($value.FreePlaces)" }
        $text = "$name - є, TTL $(($head -split ' t')[1]) с, $data"
    }
    $tcp.Close()
    return $text
}

Write-Host '1. Реєстрація учасника (Membership)'
$m = Send Post '/api/members' @{ fullName = 'Тарас Шевчук'; email = "taras.$(Get-Random)@example.com" }
Write-Host "  id=$($m.id), активний абонемент: $($m.hasActiveSubscription)"

Write-Host '2. Реєстрація з порожнім іменем і некоректною поштою -> очікуємо 400 (FluentValidation)'
Send Post '/api/members' @{ fullName = ''; email = 'taras.example.com' } | Out-Null

Write-Host '3. Заняття на завтра на 1 місце (Training)'
$start = (Get-Date).Date.AddDays(1).AddHours(19).ToString('yyyy-MM-ddTHH:mm:ss')
$c = Send Post '/api/classes' @{ title = 'Кросфіт'; coach = 'Андрій Мельник'; startsAt = $start; durationMinutes = 60; capacity = 1 }
Write-Host "  id=$($c.id), вільних місць: $($c.freePlaces)"

Write-Host '4. Заняття о 21:30 на 60 хв (клуб працює до 22:00) -> очікуємо 400'
$late = (Get-Date).Date.AddDays(1).AddHours(21.5).ToString('yyyy-MM-ddTHH:mm:ss')
Send Post '/api/classes' @{ title = 'Пізній кросфіт'; coach = 'Андрій Мельник'; startsAt = $late; durationMinutes = 60; capacity = 5 } | Out-Null

Write-Host '5. Запис без абонемента -> очікуємо 400'
Send Post "/api/classes/$($c.id)/bookings" @{ memberId = $m.id } | Out-Null

Write-Host '6. Невідомий тип абонемента -> очікуємо 400 (семантична перевірка за каталогом)'
Send Post "/api/members/$($m.id)/subscriptions" @{ plan = 'Weekly' } | Out-Null

Write-Host '7. Оформлення місячного абонемента'
$m = Send Post "/api/members/$($m.id)/subscriptions" @{ plan = 'Monthly' }
Write-Host "  абонемент: $($m.subscriptions[0].plan) $($m.subscriptions[0].startDate) - $($m.subscriptions[0].endDate), чинний до: $($m.activeUntil)"

Write-Host '8. Запис з абонементом -> успіх'
$b = Send Post "/api/classes/$($c.id)/bookings" @{ memberId = $m.id }
Write-Host "  заняття: $($b.classTitle), вільних місць: $($b.classFreePlaces), учасник: $($b.memberId)"

Write-Host '9. Повторний запис -> очікуємо 400'
Send Post "/api/classes/$($c.id)/bookings" @{ memberId = $m.id } | Out-Null

Write-Host '10. Абонемент, що перетинається з чинним -> очікуємо 400'
Send Post "/api/members/$($m.id)/subscriptions" @{ plan = 'Annual' } | Out-Null

Write-Host '11. Повторна реєстрація з тією ж поштою -> очікуємо 409'
Send Post '/api/members' @{ fullName = 'Інший Тарас'; email = $m.email } | Out-Null

Write-Host '12. Неіснуюче заняття -> очікуємо 404'
Send Get "/api/classes/$([guid]::NewGuid())" | Out-Null

Write-Host '13. Скасування запису'
$c = Send Delete "/api/classes/$($c.id)/bookings/$($m.id)"
Write-Host "  вільних місць: $($c.freePlaces), записів: $(@($c.bookings).Count)"

Write-Host '14. Сповіщення учасника (створені обробниками подій)'
Send Get "/api/members/$($m.id)/notifications" | ForEach-Object { Write-Host "  - $($_.text)" }

Write-Host '15. Рядок списку учасників (окремий DTO: без пошти та історії абонементів)'
$row = Send Get '/api/members' | Where-Object { $_.id -eq $m.id }
Write-Host "  поля: $($row.PSObject.Properties.Name -join ', ')"

Write-Host '16. Картка заняття: перше читання - з БД, результат кладеться в Memcached'
$key = "class:$($c.id)"
Write-Host "  до читання:    $(Show-Cache $key)"
$card = Send Get "/api/classes/$($c.id)"
Write-Host "  після читання: $(Show-Cache $key)"

Write-Host '17. Повторне читання - з кешу (у журналі сервера: Кеш: влучання, без SQL-запиту)'
$card = Send Get "/api/classes/$($c.id)"
Write-Host "  вільних місць: $($card.freePlaces)"

Write-Host '18. Запис на заняття - кеш картки й розкладу інвалідовано'
Send Get '/api/classes' | Out-Null
Write-Host "  до запису:    $(Show-Cache $key)"
Write-Host "                $(Show-Cache 'classes:schedule')"
Send Post "/api/classes/$($c.id)/bookings" @{ memberId = $m.id } | Out-Null
Write-Host "  після запису: $(Show-Cache $key)"
Write-Host "                $(Show-Cache 'classes:schedule')"

Write-Host '19. Нове читання - з БД, дані актуальні'
$card = Send Get "/api/classes/$($c.id)"
Write-Host "  вільних місць: $($card.freePlaces); $(Show-Cache $key)"

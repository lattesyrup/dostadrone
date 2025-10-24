// map.js - Автоматическая карта из CSV данных
ymaps.ready(init);

var myMap;
var selectedDroneId = null;

function init() {
    initializeMap();
    setupEventListeners();
    updateTimeDisplay();
    // Дроны обновятся автоматически после загрузки CSV
}

function initializeMap() {
    if (!systemData.hub) return;
    
    myMap = new ymaps.Map("map", {
        center: systemData.hub.coords,
        zoom: 12,
        controls: ['zoomControl', 'fullscreenControl']
    });
    
    showHubOnMap();
}

function showHubOnMap() {
    if (!systemData.hub) return;
    
    const hubPlacemark = new ymaps.Placemark(systemData.hub.coords, {
        balloonContent: `
            <strong>🏠 ${systemData.hub.name}</strong><br>
            📍 Единый хаб доставки
        `
    }, {
        preset: 'islands#greenIcon',
        iconColor: '#28a745'
    });
    myMap.geoObjects.add(hubPlacemark);
}

function renderDroneRoute(droneId) {
    myMap.geoObjects.removeAll();
    showHubOnMap();
    
    const flights = getDroneFlights(droneId);
    const drone = systemData.drones.find(d => d.id === parseInt(droneId));
    
    if (!flights.length || !drone) return;

    const allPoints = [];

    flights.forEach((flight, index) => {
        const routeLine = new ymaps.Polyline([flight.start, flight.end], {}, {
            strokeColor: '#FF6600',
            strokeWidth: 4,
            strokeOpacity: 0.7
        });
        myMap.geoObjects.add(routeLine);

        allPoints.push(flight.start, flight.end);

        if (index === 0) {
            const startPlacemark = new ymaps.Placemark(flight.start, {
                balloonContent: `
                    <strong>🚀 Начало полета</strong><br>
                    <hr style="margin: 5px 0;">
                    <strong>${drone.name}</strong><br>
                    🕐 Время: ${flight.plannedTime}<br>
                    ⚖️ Вес груза: ${flight.weight}кг
                `
            }, {
                preset: 'islands#greenIcon',
                iconColor: '#28a745'
            });
            myMap.geoObjects.add(startPlacemark);
        }

        const balloonContent = `
            <strong>📦 Точка доставки</strong><br>
            <hr style="margin: 5px 0;">
            <strong>${drone.name}</strong><br>
            🕐 Время: ${flight.plannedTime}<br>
            ${flight.orders.length ? `<strong>Заказы:</strong> ${flight.orders.join(', ')}<br>` : ''}
            ⚖️ Вес груза: ${flight.weight}кг<br>
            📍 Координаты: ${flight.end[0].toFixed(6)}, ${flight.end[1].toFixed(6)}
        `;

        const endPlacemark = new ymaps.Placemark(flight.end, {
            balloonContent: balloonContent
        }, {
            preset: 'islands#yellowIcon',
            iconColor: '#ffc107'
        });
        myMap.geoObjects.add(endPlacemark);
    });

    if (allPoints.length > 0) {
        myMap.setBounds(myMap.util.bounds.fromPoints(allPoints), {
            checkZoomRange: true,
            duration: 300
        });
    }
}

function setupEventListeners() {
    const droneSelect = document.getElementById('drone-select');
    if (droneSelect) {
        droneSelect.addEventListener('change', function(e) {
            const droneId = e.target.value;
            if (droneId) {
                selectDrone(droneId);
            } else {
                myMap.geoObjects.removeAll();
                showHubOnMap();
                resetDroneInfo();
            }
        });
    }
}

function selectDrone(droneId) {
    selectedDroneId = droneId;
    updateDroneInfo(droneId);
    renderDroneRoute(droneId);
    updateArrivalTime(droneId);
}

function updateDroneInfo(droneId) {
    const drone = systemData.drones.find(d => d.id === parseInt(droneId));
    if (drone) {
        document.getElementById('drone-status').textContent = drone.status === 'delivering' ? 'В доставке' : 'Доступен';
        document.getElementById('drone-status').className = drone.status;
        document.getElementById('drone-capacity').textContent = drone.capacity + ' кг';
        document.getElementById('drone-battery').textContent = drone.battery + '%';
    }
}

function resetDroneInfo() {
    document.getElementById('drone-status').textContent = '-';
    document.getElementById('drone-status').className = '';
    document.getElementById('drone-capacity').textContent = '-';
    document.getElementById('drone-battery').textContent = '-';
    document.getElementById('arrival-time').textContent = '--:--';
}

function updateArrivalTime(droneId) {
    const flights = getDroneFlights(droneId);
    if (flights.length > 0) {
        const lastFlight = flights[flights.length - 1];
        document.getElementById('arrival-time').textContent = lastFlight.plannedTime;
    } else {
        document.getElementById('arrival-time').textContent = '--:--';
    }
}

function updateTimeDisplay() {
    const now = new Date();
    document.getElementById('current-time').textContent = now.toLocaleTimeString('ru-RU');
    setTimeout(updateTimeDisplay, 1000);
}

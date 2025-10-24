let droneOperations = [];
let groupedFlights = {};
let systemData = {};

async function loadCSVFile(filename) {
    try {
        const response = await fetch(filename);
        if (!response.ok) {
            throw new Error(`Ошибка загрузки файла: ${response.status}`);
        }
        const csvText = await response.text();
        return csvText;
    } catch (error) {
        console.error('Ошибка загрузки CSV:', error);
        return null;
    }
}

function parseCSV(csvText) {
    const lines = csvText.trim().split('\n');
    const headers = lines[0].split(',').map(header => header.trim());
    
    const data = [];
    
    for (let i = 1; i < lines.length; i++) {
        const values = lines[i].split(',').map(value => value.trim());
        if (values.length === headers.length) {
            let obj = {};
            for (let j = 0; j < headers.length; j++) {
                obj[headers[j]] = values[j];
            }
            data.push(obj);
        }
    }
    
    return data;
}

function processCSVData(csvData) {
    const operations = [];
    const flights = {};
    
    // Автоматически определяем хаб из первой строки
    const firstRow = csvData[0];
    const hubCoords = [parseFloat(firstRow.y_start), parseFloat(firstRow.x_start)];
    
    // Автоматически собираем всех дронов
    const uniqueDrones = [...new Set(csvData.map(row => row.drone_id))].sort((a, b) => a - b);
    
    csvData.forEach(row => {
        const droneName = `Дрон #${row.drone_id}`;
        
        const startCoords = [parseFloat(row.y_start), parseFloat(row.x_start)];
        const endCoords = [parseFloat(row.y_end), parseFloat(row.x_end)];
        
        const startTime = row.plan_time_start.split(' ')[1];
        const endTime = row.plan_time_end ? row.plan_time_end.split(' ')[1] : ''; // Добавляем endTime
        const orders = row.order_ids ? row.order_ids.split(',').map(id => `Заказ #${id.trim()}`) : [];
        
        const operation = {
            drone: droneName,
            operation: row.operation_type,
            startTime: startTime, // Изменено с plannedTime на startTime
            endTime: endTime,     // Добавлено endTime
            orders: orders,
            startCoords: startCoords,
            endCoords: endCoords,
            weight: parseFloat(row.sum_capacity)
        };
        
        operations.push(operation);
        
        if (row.operation_type === 'Полёт') {
            if (!flights[row.drone_id]) {
                flights[row.drone_id] = [];
            }
            
            flights[row.drone_id].push({
                start: startCoords,
                end: endCoords,
                orders: orders,
                weight: parseFloat(row.sum_capacity),
                plannedTime: startTime
            });
        }
    });
    
    // Автоматически создаем systemData
    systemData = {
        hub: {
            coords: hubCoords,
            name: "Главный хаб"
        },
        drones: uniqueDrones.map(id => ({
            id: parseInt(id),
            name: `Дрон #${id}`,
            battery: 85,
            status: "delivering",
            capacity: 5
        })),
        routes: flights
    };
    
    return { operations, flights, systemData };
}

async function initializeData() {
    const csvText = await loadCSVFile('../test/plan.csv');
    
    if (!csvText) {
        console.error('Не удалось загрузить CSV файл');
        return;
    }
    
    const csvData = parseCSV(csvText);
    const processedData = processCSVData(csvData);
    
    droneOperations = processedData.operations;
    groupedFlights = processedData.flights;
    systemData = processedData.systemData;
    
    updateTableData();
    updateDroneDropdown();
    
    // Инициализируем таблицу после загрузки данных
    if (typeof initializeTable === 'function') {
        initializeTable();
    }
    
    // Переинициализируем карту после загрузки данных
    if (typeof initializeMap === 'function') {
        initializeMap();
    }
}

function updateTableData() {
    if (typeof updateTableBody === 'function') {
        updateTableBody(droneOperations);
    }
}

function updateDroneDropdown() {
    const select = document.getElementById('drone-select');
    if (select && systemData.drones) {
        while (select.children.length > 1) {
            select.removeChild(select.lastChild);
        }
        
        systemData.drones.forEach(drone => {
            const option = document.createElement('option');
            option.value = drone.id;
            option.textContent = drone.name;
            select.appendChild(option);
        });
    }
}

function getDroneFlights(droneId) {
    return groupedFlights[droneId] || [];
}

// Инициализируем данные при загрузке
document.addEventListener('DOMContentLoaded', function() {
    initializeData();
});
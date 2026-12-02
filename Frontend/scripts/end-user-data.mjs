import fs from "node:fs";

const DB_PATH = new URL("../db.json", import.meta.url);
const db = JSON.parse(fs.readFileSync(DB_PATH, "utf8"));
const created = [];
const now = new Date();
const currentYear = now.getFullYear();
const currentMonth = now.getMonth();
const currentDay = now.getDate();
const currentMonthKey = `${currentYear}-${String(currentMonth + 1).padStart(2, "0")}`;
const USER_ID = "2";
const USER_FILTER_ID = Number(USER_ID);
const METER_NUMBER = "MNG-20418";

function dateKey(date) {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, "0");
    const day = String(date.getDate()).padStart(2, "0");
    return `${year}-${month}-${day}`;
}

function monthKey(date) {
    return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, "0")}`;
}

function requireArray(name) {
    if (!Array.isArray(db[name])) {
        throw new Error(`Expected db.${name} to be an array.`);
    }
    return db[name];
}

function setArrayIfMissing(name, values) {
    if (db[name] === undefined || (Array.isArray(db[name]) && db[name].length === 0)) {
        db[name] = values;
        created.push(name);
    }
    return requireArray(name);
}

function buildBillDays(bill) {
    const [year, month] = bill.month.split("-").map(Number);
    if (!Number.isInteger(year) || !Number.isInteger(month) || month < 1 || month > 12) {
        throw new Error(`Cannot create bill readings for invalid month: ${bill.month}`);
    }

    const monthDate = new Date(year, month - 1, 1);
    const offset =
        (currentYear - monthDate.getFullYear()) * 12 +
        currentMonth -
        monthDate.getMonth();
    const daysInMonth = new Date(year, month, 0).getDate();
    const daysToCreate = offset === 0 ? Math.min(currentDay, daysInMonth) : daysInMonth;
    let reading = 6200 + Math.max(0, 11 - offset) * 850;
    const rows = [];

    for (let day = 1; day <= daysToCreate; day += 1) {
        const consumption = Number((7 + ((day * 17 + offset * 11) % 170) / 10).toFixed(2));
        reading = Number((reading + consumption).toFixed(2));
        rows.push({
            id: `${bill.id}-${String(day).padStart(2, "0")}`,
            billId: bill.id,
            date: dateKey(new Date(year, month - 1, day)),
            reading,
            consumption,
            cost: Number((consumption * 7.5).toFixed(2)),
        });
    }

    return rows;
}

function buildBills() {
    const bills = [];
    const billDays = [];

    for (let offset = 11; offset >= 0; offset -= 1) {
        const monthDate = new Date(currentYear, currentMonth - offset, 1);
        const month = monthKey(monthDate);
        const id = `bill-${month}`;
        const provisionalBill = { id, month };
        const days = buildBillDays(provisionalBill);
        const amount = Number(
            days.reduce((total, day) => total + day.cost, 0).toFixed(2),
        );
        const status =
            offset === 0
                ? "Pending"
                : offset === 1 || offset % 4 === 0
                  ? "Overdue"
                  : "Paid";

        bills.push({
            id,
            userId: USER_FILTER_ID,
            month,
            monthLabel: monthDate.toLocaleDateString("en-IN", {
                month: "long",
                year: "numeric",
            }),
            amount,
            dueDate: dateKey(new Date(monthDate.getFullYear(), monthDate.getMonth() + 1, 10)),
            status,
        });
        billDays.push(...days);
    }

    return { bills, billDays };
}

function buildConsumption(labels, seed) {
    return labels.map((label, index) => ({
        id: `${seed}-${String(index + 1).padStart(2, "0")}`,
        label,
        current: Number((8 + ((index * 13 + seed.length * 3) % 180) / 10).toFixed(1)),
        previous: Number((7 + ((index * 9 + seed.length * 5) % 160) / 10).toFixed(1)),
    }));
}

const user = requireArray("users").find((item) => String(item.id) === USER_ID);
if (!user) {
    throw new Error(`Expected an existing end-user account with id ${USER_ID}.`);
}

if (!user.phone) user.phone = "+91 9876543210";
if (!user.notificationPreferences) {
    user.notificationPreferences = { email: true, sms: false };
    created.push("users[2].notificationPreferences");
}

const generated = buildBills();
const bills = setArrayIfMissing("bills", generated.bills);
for (const bill of bills) {
    if (bill.userId === USER_ID) bill.userId = USER_FILTER_ID;
}
const billDays = setArrayIfMissing(
    "billDays",
    bills.flatMap((bill) => buildBillDays(bill)),
);
const meterReadings = setArrayIfMissing(
    "meterReadings",
    billDays.map((day) => ({
        id: `meter-${day.id}`,
        userId: USER_FILTER_ID,
        meterNumber: METER_NUMBER,
        date: day.date,
        reading: day.reading,
        difference: day.consumption,
        notes: "Daily smart meter reading",
    })),
);
for (const reading of meterReadings) {
    if (reading.userId === USER_ID) reading.userId = USER_FILTER_ID;
}
const currentBill = bills.find((bill) => bill.month === currentMonthKey);
if (!currentBill) {
    throw new Error(`Expected a bill for the current month (${currentMonthKey}).`);
}

const currentDayReadings = billDays.filter(
    (day) => day.billId === currentBill.id && day.date === dateKey(now),
);
const lastPaidBill = bills
    .filter((bill) => bill.status === "Paid")
    .sort((left, right) => right.month.localeCompare(left.month))[0];
const outstandingBalance = Number(
    bills
        .filter((bill) => bill.status !== "Paid")
        .reduce((total, bill) => total + bill.amount, 0)
        .toFixed(2),
);

setArrayIfMissing("dashboardSummary", [{
    id: "1",
    userName: user.name,
    zoneName: "Mangalore",
    meterNumber: METER_NUMBER,
    lastSynced: now.toLocaleString("en-IN", {
        dateStyle: "medium",
        timeStyle: "short",
    }),
    currentConsumptionKwh: currentDayReadings[0]?.consumption ?? 0,
    currentMonthBill: currentBill.amount,
    billDueDate: currentBill.dueDate,
    outstandingBalance,
    lastPaymentAmount: lastPaidBill?.amount ?? 0,
    lastPaymentDate: lastPaidBill?.dueDate ?? dateKey(now),
}]);

const weekdays = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"];
const monthLabels = Array.from({ length: currentDay }, (_, index) =>
    String(index + 1).padStart(2, "0"),
);
const yearLabels = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"]
    .slice(0, currentMonth + 1);

setArrayIfMissing(
    "dayConsumption",
    buildConsumption(
        Array.from({ length: 24 }, (_, hour) => `${String(hour).padStart(2, "0")}:00`),
        "day",
    ),
);
setArrayIfMissing("weekConsumption", buildConsumption(weekdays, "week"));
setArrayIfMissing("monthConsumption", buildConsumption(monthLabels, "month"));
setArrayIfMissing("yearConsumption", buildConsumption(yearLabels, "year"));

const notificationTypes = [
    ["bill-generated", "Your monthly bill is ready", "View the latest bill details.", "View bill"],
    ["payment-due", "Payment reminder", "A bill is awaiting payment.", "Review bills"],
    ["payment-received", "Payment received", "Your recent payment has been recorded.", "View bills"],
    ["high-consumption", "Usage update", "Your electricity usage is higher than usual.", "View meter data"],
    ["maintenance", "Service update", "Scheduled maintenance information is available.", "View alerts"],
];
const generatedNotifications = Array.from({ length: 12 }, (_, index) => {
    const [type, title, message, actionLabel] =
        notificationTypes[index % notificationTypes.length];
    const createdAt = new Date(now);
    createdAt.setDate(createdAt.getDate() - index * 2);

    return {
        id: `notification-${String(index + 1).padStart(3, "0")}`,
        userId: USER_FILTER_ID,
        type,
        title,
        message,
        createdAt: createdAt.toISOString(),
        isRead: index % 3 === 0,
        actionLabel,
        actionTo: type === "high-consumption" ? "/user/meter-data" : "/user/bills",
    };
});
const notifications = setArrayIfMissing("notifications", generatedNotifications);
for (const notification of notifications) {
    if (notification.userId === USER_ID) {
        notification.userId = USER_FILTER_ID;
    }
}

fs.writeFileSync(DB_PATH, `${JSON.stringify(db, null, 2)}\n`);
console.log(`Added: ${created.join(", ") || "no base collections"}`);
console.log(
    `Prepared end-user fixtures for user ${USER_ID}: ${bills.length} bills, ${billDays.length} bill readings, ${meterReadings.length} meter readings.`,
);

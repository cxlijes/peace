const byId = id => document.getElementById(id);
const form = byId("questionnaire-form");
const participantCheckbox = byId("isParticipantOrFamilyMember");
const error = byId("error");
const notice = byId("notice");
const routes = {
    "/": "questionnaire",
    "/index.html": "questionnaire",
    "/questionnaire": "questionnaire",
    "/roadmap": "roadmap"
};
const sections = ["questionnaire", "roadmap"];
const fields = ["fullName", "citizenship", "entryDate", "measureCode"];
let requestToken;

function showMessage(element, message) {
    element.textContent = message;
    element.hidden = !message;
}

function showPage(section) {
    for (const id of sections) {
        byId(id).hidden = id !== section;
    }
    byId("sections").hidden = false;
    for (const link of byId("sections").querySelectorAll("a")) {
        if (routes[link.pathname] === section) link.setAttribute("aria-current", "page");
        else link.removeAttribute("aria-current");
    }
}

function showFieldErrors(errors = {}) {
    let firstInvalidField;
    for (const name of [...fields, participantCheckbox.name]) {
        const input = form.elements.namedItem(name);
        const key = name[0].toUpperCase() + name.slice(1);
        const message = errors[key] || "";
        showMessage(byId(name + "-error"), message);
        if (message) {
            input.setAttribute("aria-invalid", "true");
            firstInvalidField ??= input;
        } else {
            input.removeAttribute("aria-invalid");
        }
    }
    firstInvalidField?.focus();
}

function setDate(element, isoDate) {
    const [year, month, day] = isoDate.split("-");
    element.dateTime = isoDate;
    element.textContent = day + "." + month + "." + year;
}

function showRoadmap(roadmap) {
    const { questionnaire } = roadmap;
    byId("roadmap-measure").textContent = questionnaire.supportMeasure.name;
    byId("roadmap-name").textContent = questionnaire.fullName;
    setDate(byId("roadmap-entry"), questionnaire.entryDate);

    const cards = roadmap.steps.map(({ rule, deadline }) => {
        const card = byId("step-template").content.cloneNode(true);
        const field = name => card.querySelector('[data-field="' + name + '"]');
        field("name").textContent = rule.name;
        field("action").textContent = rule.action;
        showMessage(field("agency"), rule.agency ?? "");

        const documents = field("documents");
        for (const documentName of rule.documents) {
            const item = document.createElement("li");
            item.textContent = documentName;
            documents.append(item);
        }
        documents.hidden = rule.documents.length === 0;

        if (deadline) {
            setDate(field("deadline"), deadline);
            field("description").textContent = rule.deadlineDescription;
            field("schedule").hidden = false;
        }
        return card;
    });

    const steps = byId("steps");
    steps.replaceChildren(...cards);
    steps.hidden = cards.length === 0;
    const emptyMessage = questionnaire.isParticipantOrFamilyMember
        ? "Для выбранной меры шагов пока нет"
        : "Меры в этой карте предусмотрены для участников программы и членов их семей";
    showMessage(byId("no-steps"), cards.length ? "" : emptyMessage);
    showPage("roadmap");
}


async function start() {
    const optionsResponse = await fetch("/api/options");
    if (!optionsResponse.ok) throw new Error("Options unavailable");
    const options = await optionsResponse.json();
    requestToken = options.requestToken;
    const section = routes[location.pathname] || "questionnaire";

    if (section === "roadmap") {
        const response = await fetch("/api/roadmap");
        if (response.ok) return showRoadmap(await response.json());
        if (response.status !== 404) throw new Error("Roadmap unavailable");
        history.replaceState(null, "", "/questionnaire");
        showMessage(notice, "Сначала заполните анкету");
    }

    const response = await fetch("/api/questionnaire");
    if (!response.ok) throw new Error("Questionnaire unavailable");
    const data = await response.json();

    const measureSelect = form.elements.namedItem("measureCode");
    for (const measure of options.measures) {
        measureSelect.add(new Option(measure.name, measure.code));
    }
    for (const name of fields) {
        form.elements.namedItem(name).value = data[name] ?? "";
    }
    participantCheckbox.checked = data.isParticipantOrFamilyMember;
    showPage("questionnaire");
}

form.addEventListener("submit", async event => {
    event.preventDefault();
    const button = form.querySelector('button[type="submit"]');
    showFieldErrors();
    showMessage(notice, "");
    showMessage(error, "");
    button.disabled = true;

    try {
        const response = await fetch(form.action, {
            method: form.method,
            headers: { "X-CSRF-TOKEN": requestToken },
            body: new FormData(form)
        });
        if (response.status === 422) return showFieldErrors(await response.json());
        if (!response.ok) throw new Error("Save failed");
        showMessage(notice, "Анкета успешно сохранена");
    } catch {
        showMessage(error, "Не удалось выполнить запрос. Обновите страницу и попробуйте еще раз");
    } finally {
        button.disabled = false;
    }
});

start().catch(() => showMessage(error, "Не удалось загрузить страницу. Откройте ее через запущенное приложение"));

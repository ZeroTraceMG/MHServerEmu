if (dashboardConfig == null) {
	const dashboardConfig = { originSuffix: "" }
}

(function() {
const apiUtil = {
	handleReadyStateChange(xhr, callback) {
		if (xhr.readyState != 4) return;

		let response = null;
		if (xhr.responseText != "") {
			try { response = JSON.parse(xhr.responseText); } catch { response = null; }
		}

		callback({ ok: xhr.status >= 200 && xhr.status < 300, status: xhr.status, data: response });
	},

	get(path, callback) {
		const xhr = new XMLHttpRequest();
		xhr.open("GET", window.location.origin + dashboardConfig.originSuffix + path, true);
		xhr.onreadystatechange = () => this.handleReadyStateChange(xhr, callback);
		xhr.send();
	},

	post(path, data, callback) {
		const xhr = new XMLHttpRequest();
		xhr.open("POST", window.location.origin + dashboardConfig.originSuffix + path, true);
		xhr.onreadystatechange = () => this.handleReadyStateChange(xhr, callback);
		xhr.setRequestHeader("Content-Type", "application/json");
		xhr.send(JSON.stringify(data));
	},
}

const htmlUtil = {
	createAndAppendChild(parent, tagName, text = "") {
		const child = document.createElement(tagName);
		if (text !== "") child.appendChild(document.createTextNode(text));
		parent.appendChild(child);
		return child;
	},

	clear(node) { node.innerHTML = ""; },

	createAndAppendList(parent, listData, isOrdered = false) {
		const list = this.createAndAppendChild(parent, isOrdered ? "ol" : "ul");
		for (const item of listData) this.createAndAppendChild(list, "li", item);
		return list;
	},

	createAndAppendTable(parent, tableData, useHeader = true) {
		const tableContainer = this.createAndAppendChild(parent, "div");
		tableContainer.className = "table-container";
		const table = this.createAndAppendChild(tableContainer, "table");

		for (let rowIndex = 0; rowIndex < tableData.length; rowIndex++) {
			const row = this.createAndAppendChild(table, "tr");
			for (const cellData of tableData[rowIndex]) {
				this.createAndAppendChild(row, useHeader && rowIndex == 0 ? "th" : "td", cellData);
			}
		}

		return table;
	},
}

const stringUtil = {
	bigIntToHexString(value, upper = true) {
		let str = BigInt(value).toString(16);
		if (upper) str = str.toUpperCase();
		return str;
	},

	formatTimeDiff(timeMS) {
		const hours = Math.floor(timeMS / 3600000);
		const minutes = Math.floor((timeMS % 3600000) / 60000);
		const seconds = Math.floor((timeMS % 60000) / 1000);
		return [hours, minutes, seconds].map(part => part.toString().padStart(2, "0")).join(":");
	},
}

const uiState = {
	setHeroStatus(title, detail) {
		document.getElementById("hero-status-text").textContent = title;
		document.getElementById("hero-status-detail").textContent = detail;
	},
}

const tabManager = {
	initialize(tabs) {
		for (const tab of tabs) {
			document.getElementById(`${tab.tabName}-tab-button`).onclick = () => this.openTab(tab);
			tab.initialize();
		}
		this.openTab(tabs[0]);
	},

	openTab(tab) {
		for (const tabNode of document.getElementsByClassName("tab-content")) tabNode.style.display = "none";
		for (const button of document.querySelectorAll(".tab-button-container button")) button.classList.remove("active");
		document.getElementById(`${tab.tabName}-tab`).style.display = "block";
		document.getElementById(`${tab.tabName}-tab-button`).classList.add("active");
	},
}

const serverStatusTab = {
	tabName: "server-status",

	initialize() {
		document.getElementById("server-status-button").onclick = () => this.requestData();
		this.requestData();
	},

	requestData() {
		uiState.setHeroStatus("Refreshing server status", "Pulling live counters from the server.");
		apiUtil.get("/ServerStatus", response => this.onDataReceived(response));
	},

	onDataReceived(response) {
		if (!response.ok || response.data == null) return;

		const data = response.data;
		const container = document.getElementById("server-status-container");
		htmlUtil.clear(container);

		const card = htmlUtil.createAndAppendChild(container, "div");
		card.className = "panel-card";
		htmlUtil.createAndAppendList(card, [
			`Uptime: ${stringUtil.formatTimeDiff((data.CurrentTime - data.StartupTime) * 1000)}`,
			`[GameInstance] Games: ${data.GisGames} | Players: ${data.GisPlayers}`,
			`[Leaderboard] Leaderboards: ${data.Leaderboards}`,
			`[PlayerManager] Games: ${data.PlayerManagerGames} | Players: ${data.PlayerManagerPlayers} | Sessions: ${data.PlayerManagerActiveSessions} [${data.PlayerManagerPendingSessions}]`,
			`[GroupingManager] Players: ${data.GroupingManagerPlayers}`,
			`[Frontend] Connections: ${data.FrontendConnections} | Clients: ${data.FrontendClients}`,
			`[Auth] Handlers: ${data.WebFrontendHandlers} | Handled Requests: ${data.WebFrontendHandledRequests}`,
		]);
	},
}

const metricsTab = {
	tabName: "metrics",
	metricTables: new Map(),

	initialize() {
		document.getElementById("metrics-button").onclick = () => this.requestData();
		document.getElementById("metrics-game-select").onchange = () => this.selectGameMetric(document.getElementById("metrics-game-select").value);
	},

	requestData() {
		uiState.setHeroStatus("Refreshing metrics", "Loading memory and game performance data.");
		apiUtil.get("/Metrics/Performance", response => this.onDataReceived(response));
	},

	onDataReceived(response) {
		if (!response.ok || response.data == null) return;

		const data = response.data;
		const metadataContainer = document.getElementById("metrics-report-metadata");
		htmlUtil.clear(metadataContainer);
		const metadataCard = htmlUtil.createAndAppendChild(metadataContainer, "div");
		metadataCard.className = "panel-card";
		htmlUtil.createAndAppendChild(metadataCard, "p", `Report 0x${stringUtil.bigIntToHexString(data.Id)}`);

		const memoryContainer = document.getElementById("metrics-memory-container");
		htmlUtil.clear(memoryContainer);
		htmlUtil.createAndAppendList(memoryContainer, [
			`GCIndex: ${data.Memory.GCIndex}`,
			`GCCounts: Gen0=${data.Memory.GCCountGen0}, Gen1=${data.Memory.GCCountGen1}, Gen2=${data.Memory.GCCountGen2}`,
			`HeapSizeBytes: ${data.Memory.HeapSizeBytes.toLocaleString()} / ${data.Memory.TotalCommittedBytes.toLocaleString()}`,
			`PauseTimePercentage: ${data.Memory.PauseTimePercentage}%`,
			`PauseDuration: ${this.formatTracker(data.Memory.PauseDuration)}`,
		]);

		this.metricTables.clear();
		for (const key in data.Games) {
			for (const metric in data.Games[key]) {
				if (!this.metricTables.has(metric))
					this.metricTables.set(metric, [["GameId", "Avg", "Mdn", "Last", "Min", "Max"]]);

				const tracker = data.Games[key][metric];
				this.metricTables.get(metric).push([
					`0x${stringUtil.bigIntToHexString(key)}`,
					tracker.Average.toFixed(2),
					tracker.Median.toFixed(2),
					tracker.Last.toFixed(2),
					tracker.Min.toFixed(2),
					tracker.Max.toFixed(2),
				]);
			}
		}

		const select = document.getElementById("metrics-game-select");
		select.innerHTML = "";
		const metricNames = Array.from(this.metricTables.keys()).sort();
		for (const metricName of metricNames) {
			const option = document.createElement("option");
			option.value = metricName;
			option.textContent = metricName;
			select.appendChild(option);
		}

		if (metricNames.length > 0) this.selectGameMetric(metricNames[0]);
	},

	selectGameMetric(metric) {
		const container = document.getElementById("metrics-game-container");
		htmlUtil.clear(container);
		if (!this.metricTables.has(metric)) {
			const empty = htmlUtil.createAndAppendChild(container, "div", "No game metrics available yet.");
			empty.className = "empty-state";
			return;
		}
		htmlUtil.createAndAppendTable(container, this.metricTables.get(metric));
	},

	formatTracker(data) {
		return `Avg=${data.Average.toFixed(2)} | Mdn=${data.Median.toFixed(2)} | Last=${data.Last.toFixed(2)} | Min=${data.Min.toFixed(2)} | Max=${data.Max.toFixed(2)}`;
	},
}

const regionReportTab = {
	tabName: "region-report",

	initialize() {
		document.getElementById("region-report-button").onclick = () => this.requestData();
	},

	requestData() {
		uiState.setHeroStatus("Refreshing region report", "Loading active region information.");
		apiUtil.get("/RegionReport", response => this.onDataReceived(response));
	},

	onDataReceived(response) {
		if (!response.ok || response.data == null) return;

		const rows = [["GameId", "RegionId", "Name", "Difficulty", "Uptime"]];
		for (const region of response.data.Regions)
			rows.push([region.GameId, region.RegionId, region.Name, region.DifficultyTier, region.Uptime]);

		const container = document.getElementById("region-report-container");
		htmlUtil.clear(container);
		htmlUtil.createAndAppendTable(container, rows);
	},
}

const createAccountTab = {
	tabName: "create-account",

	initialize() {
		document.getElementById("create-account-submit-button").onclick = () => this.submit();
	},

	submit() {
		const email = document.getElementById("create-account-email").value.trim();
		const playerName = document.getElementById("create-account-player-name").value.trim();
		const password = document.getElementById("create-account-password").value;
		const confirmPassword = document.getElementById("create-account-confirm-password").value;

		if (password !== confirmPassword) {
			alert("Passwords do not match.");
			return;
		}

		apiUtil.post("/AccountManagement/Create", { Email: email, PlayerName: playerName, Password: password }, response => {
			if (!response.ok || response.data == null) {
				alert("Failed to create account.");
				return;
			}

			if (response.data.Result === 0) {
				alert("Account created.");
				return;
			}

			alert(`Account creation failed. Result code: ${response.data.Result}`);
		});
	},
}

const configStudioTab = {
	tabName: "config-studio",
	state: null,

	initialize() {
		document.getElementById("config-refresh-button").onclick = () => this.load();
		document.getElementById("config-save-button").onclick = () => this.save();
		document.getElementById("config-search").oninput = () => this.applySearch();
	},

	load() {
		uiState.setHeroStatus("Loading config studio", "Reading config schema and overrides.");
		apiUtil.get("/ConfigEditor", response => this.onLoaded(response));
	},

	onLoaded(response) {
		if (!response.ok || response.data == null) {
			this.showMessage("Failed to load configuration metadata.", false);
			return;
		}

		this.state = response.data;
		document.getElementById("config-editor-notice").textContent = response.data.RestartNotice;
		document.getElementById("config-override-path").textContent = response.data.ConfigOverridePath;
		document.getElementById("config-base-path").textContent = response.data.ConfigPath;

		this.renderSummary();
		this.renderSidebar();
		this.renderSections();
		this.applySearch();
	},

	renderSummary() {
		const container = document.getElementById("config-summary");
		htmlUtil.clear(container);

		let totalFields = 0;
		let overriddenFields = 0;
		for (const section of this.state.Sections) {
			totalFields += section.Fields.length;
			overriddenFields += section.Fields.filter(field => field.IsOverridden).length;
		}

		container.appendChild(this.createSummaryCard("Sections", `${this.state.Sections.length}`, "Config groups discovered from the server config classes."));
		container.appendChild(this.createSummaryCard("Fields", `${totalFields}`, "Editable settings exposed in the visual editor."));
		container.appendChild(this.createSummaryCard("Overrides", `${overriddenFields}`, "Values currently written to ConfigOverride.ini."));
	},

	createSummaryCard(title, value, description) {
		const card = document.createElement("div");
		card.className = "summary-card";
		htmlUtil.createAndAppendChild(card, "span", title).className = "meta-label";
		htmlUtil.createAndAppendChild(card, "h3", value);
		htmlUtil.createAndAppendChild(card, "p", description);
		return card;
	},

	renderSidebar() {
		const list = document.getElementById("config-sections-list");
		htmlUtil.clear(list);
		document.getElementById("config-section-count").textContent = this.state.Sections.length;

		for (const section of this.state.Sections) {
			const button = document.createElement("button");
			button.className = "sidebar-section-button";
			button.dataset.sectionName = section.Name;
			button.onclick = () => document.getElementById(`config-section-${section.Name}`).scrollIntoView({ behavior: "smooth", block: "start" });

			const overriddenCount = section.Fields.filter(field => field.IsOverridden).length;
			button.innerHTML = `<strong>${section.Label}</strong><small>${section.Fields.length} fields • ${overriddenCount} override(s)</small>`;
			list.appendChild(button);
		}
	},

	renderSections() {
		const container = document.getElementById("config-sections-container");
		htmlUtil.clear(container);

		for (const section of this.state.Sections) {
			const sectionCard = document.createElement("section");
			sectionCard.className = "config-section-card";
			sectionCard.id = `config-section-${section.Name}`;

			const head = htmlUtil.createAndAppendChild(sectionCard, "div");
			head.className = "config-section-head";
			const headingWrap = htmlUtil.createAndAppendChild(head, "div");
			htmlUtil.createAndAppendChild(headingWrap, "h3", section.Label);
			htmlUtil.createAndAppendChild(headingWrap, "p", `${section.Fields.length} fields in [${section.Name}]`);
			htmlUtil.createAndAppendChild(head, "span", `${section.Fields.filter(field => field.IsOverridden).length} override(s)`).className = "pill";

			const grid = htmlUtil.createAndAppendChild(sectionCard, "div");
			grid.className = "config-fields-grid";
			for (const field of section.Fields) grid.appendChild(this.createFieldCard(section, field));

			container.appendChild(sectionCard);
		}
	},

	createFieldCard(section, field) {
		const card = document.createElement("article");
		card.className = "config-field-card";
		card.dataset.sectionName = section.Name;
		card.dataset.fieldKey = field.Key;
		card.dataset.searchText = `${section.Name} ${section.Label} ${field.Key} ${field.Label} ${field.Description ?? ""}`.toLowerCase();
		card.dataset.overridden = field.IsOverridden ? "true" : "false";

		const head = htmlUtil.createAndAppendChild(card, "div");
		head.className = "config-field-head";

		const titleWrap = htmlUtil.createAndAppendChild(head, "div");
		titleWrap.className = "config-field-title";
		htmlUtil.createAndAppendChild(titleWrap, "h4", field.Label);
		htmlUtil.createAndAppendChild(titleWrap, "span", field.Key).className = "config-field-key";
		htmlUtil.createAndAppendChild(titleWrap, "span", field.ValueType).className = "field-chip";

		const actions = htmlUtil.createAndAppendChild(head, "div");
		actions.className = "config-field-actions";

		const toggleLabel = document.createElement("label");
		toggleLabel.className = "toggle-row";
		const toggle = document.createElement("input");
		toggle.type = "checkbox";
		toggle.checked = field.IsOverridden;
		toggle.onchange = () => this.updateFieldState(card, toggle.checked);
		toggleLabel.appendChild(toggle);
		toggleLabel.appendChild(document.createTextNode("Use override"));
		actions.appendChild(toggleLabel);

		const inheritButton = htmlUtil.createAndAppendChild(actions, "button", "Inherit");
		inheritButton.type = "button";
		inheritButton.onclick = () => this.resetField(card, field);

		if (field.Description) {
			const description = htmlUtil.createAndAppendChild(card, "p", field.Description);
			description.className = "config-field-description";
		}

		const body = htmlUtil.createAndAppendChild(card, "div");
		body.className = "config-field-body";

		const controlColumn = htmlUtil.createAndAppendChild(body, "div");
		controlColumn.className = "field-control-row";
		htmlUtil.createAndAppendChild(controlColumn, "label", "Override Value");
		controlColumn.appendChild(this.createFieldControl(section, field));

		const metaColumn = htmlUtil.createAndAppendChild(body, "div");
		metaColumn.className = "field-meta-list";
		metaColumn.appendChild(this.createMetaRow("Effective", field.EffectiveValue ?? ""));
		metaColumn.appendChild(this.createMetaRow("Base", field.BaseValue ?? ""));
		metaColumn.appendChild(this.createMetaRow("Default", field.DefaultValue ?? ""));

		this.updateFieldState(card, field.IsOverridden);
		return card;
	},

	createFieldControl(section, field) {
		let control;

		if (field.ValueType === "bool") {
			control = document.createElement("select");
			control.innerHTML = "<option value=\"true\">true</option><option value=\"false\">false</option>";
			control.value = (field.OverrideValue ?? field.EffectiveValue ?? "false").toLowerCase();
		} else if (field.ValueType === "enum") {
			control = document.createElement("select");
			for (let index = 0; index < field.EnumOptions.length; index++) {
				const option = document.createElement("option");
				option.value = field.EnumOptions[index];
				option.textContent = `${field.EnumOptionLabels[index]} (${field.EnumOptions[index]})`;
				control.appendChild(option);
			}
			control.value = field.OverrideValue ?? field.EffectiveValue ?? field.DefaultValue;
		} else if (field.ValueType === "string" && ((field.EffectiveValue ?? "").length > 64 || (field.Description ?? "").length > 120)) {
			control = document.createElement("textarea");
			control.value = field.OverrideValue ?? "";
			control.placeholder = field.EffectiveValue ?? "";
		} else {
			control = document.createElement("input");
			control.value = field.OverrideValue ?? "";
			control.placeholder = field.EffectiveValue ?? "";
			control.type = field.ValueType === "float" || field.ValueType === "int" || field.ValueType === "uint" || field.ValueType === "long" || field.ValueType === "ulong" ? "number" : "text";
			control.step = field.ValueType === "float" ? "any" : "1";
		}

		control.dataset.sectionName = section.Name;
		control.dataset.fieldKey = field.Key;
		return control;
	},

	createMetaRow(label, value) {
		const row = document.createElement("div");
		row.className = "field-meta-row";
		htmlUtil.createAndAppendChild(row, "span", label);
		htmlUtil.createAndAppendChild(row, "code", value === "" ? "(empty)" : value);
		return row;
	},

	updateFieldState(card, isOverridden) {
		card.dataset.overridden = isOverridden ? "true" : "false";
		card.querySelector("[data-field-key]").disabled = !isOverridden;
	},

	resetField(card, field) {
		card.querySelector(".toggle-row input").checked = false;
		const control = card.querySelector("[data-field-key]");
		if (control.tagName === "SELECT") control.value = field.EffectiveValue ?? field.DefaultValue ?? "";
		else control.value = "";
		this.updateFieldState(card, false);
	},

	applySearch() {
		const query = document.getElementById("config-search").value.trim().toLowerCase();
		const buttons = document.querySelectorAll(".sidebar-section-button");
		const sections = document.querySelectorAll(".config-section-card");

		for (const section of sections) {
			let visibleSection = query === "";
			for (const field of section.querySelectorAll(".config-field-card")) {
				const visible = query === "" || field.dataset.searchText.includes(query);
				field.classList.toggle("hidden", !visible);
				if (visible) visibleSection = true;
			}
			section.classList.toggle("hidden", !visibleSection);
		}

		for (const button of buttons) {
			const section = document.getElementById(`config-section-${button.dataset.sectionName}`);
			button.classList.toggle("hidden", section.classList.contains("hidden"));
		}
	},

	collectPayload() {
		const payload = { Sections: [] };
		for (const section of this.state.Sections) {
			const sectionPayload = { Name: section.Name, Fields: [] };
			for (const field of section.Fields) {
				const card = document.querySelector(`.config-field-card[data-section-name="${section.Name}"][data-field-key="${field.Key}"]`);
				sectionPayload.Fields.push({
					Key: field.Key,
					IsOverridden: card.querySelector(".toggle-row input").checked,
					Value: card.querySelector("[data-field-key]").value,
				});
			}
			payload.Sections.push(sectionPayload);
		}
		return payload;
	},

	save() {
		if (this.state == null) return;
		uiState.setHeroStatus("Saving overrides", "Writing ConfigOverride.ini from the visual editor.");
		apiUtil.post("/ConfigEditor", this.collectPayload(), response => this.onSaved(response));
	},

	onSaved(response) {
		const message = response.data?.Message ?? "Failed to save overrides.";
		if (!response.ok || response.data == null || response.data.Success !== true) {
			this.showMessage(message, false);
			return;
		}

		this.showMessage(message, true);
		this.load();
	},

	showMessage(message, isSuccess) {
		let banner = document.getElementById("config-message-banner");
		if (banner == null) {
			banner = document.createElement("div");
			banner.id = "config-message-banner";
			document.getElementById("config-summary").before(banner);
		}
		banner.className = `message-banner ${isSuccess ? "success" : "error"}`;
		banner.textContent = message;
	},
}

tabManager.initialize([serverStatusTab, metricsTab, regionReportTab, createAccountTab, configStudioTab]);
configStudioTab.load();
})();

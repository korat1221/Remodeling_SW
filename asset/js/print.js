window.addEventListener("message", async (event) => {
  let o = event.data;
  if (o.print) {
    window.print();
  } else if (o.init) {
    let i = -1;

    $("div").remove();

    while (++i < o.pages.length) {
      if (i > 0) {
        $("body").append("<div style='page-break-before:always'></div>");
      }
      $("body").append($("<div>").load("/print/" + o.pages[i]));
    }

    setTimeout(() => {
      fillReport(o, document);

      setTimeout(() => {
        const ifrms = document.querySelectorAll('.ifrm-chart1');

        let i = -1;
          while (++i < ifrms.length) {
              if (o.chart[i]) {
                  o.chart[i].chart = true;
                  ifrms[i].contentWindow.postMessage(o.chart[i], "*");
              }
        }
      }, 1000);
    }, 100);
  }
});

function fillReport(o, root) {
      let i = -1, j;

      while (++i < o.items.length) {
        let item = o.items[i];

        j = -1;
        while (++j < item.data.length) {
          let el = item.data[j]; 

            // 'cname'이 'projectnum'인 값을 찾아 projectNum 변수에 저장
            if (item.cname === 'projectnum') {
              projectNum = el.val;
            }         
          $(root).find("." + item.cname.trim())
            .eq(el.idx)
            .html(el.val); 
        }
        
       if (item.cname === "zebLevel") {
         item.data.forEach(el => {
          let $target = $(root).find(".zebLevel").eq(el.idx);

            switch (el.val) {
              case "ZEB 5등급":
              $target.css("background-color", "#FFC000"); // 연한 빨강
              break;
              case "ZEB 4등급":
                $target.css("background-color", "#FFF2CC"); // 연한 초록
                break;
              case "ZEB 3등급":
                $target.css("background-color", "#C6E0B4"); // 연한 파랑
                break;
              case "ZEB 2등급":
                $target.css("background-color", "#92D050"); // 연한 파랑
                break;
              case "ZEB 1등급":
                $target.css("background-color", "#009900"); // 연한 파랑
                break;
              case "None":
                $target.css("background-color", "red"); // 연한 파랑
                break;
              default:
                $target.css("background-color", "red"); // 기본 회색
                break;
            }       
          });
        }

      }

      // 모든 셀을 채운 뒤 그림은 한 번만 그린다.
        let projectNumValue = o.items.find(item => item.cname === "projectnum");
        let zoneLayersValue = o.items.find(item => item.cname === "zone_layers");
        let coolingLayersValue = o.items.find(item => item.cname === "cooling_layers");
        let heatingLayersValue = o.items.find(item => item.cname === "heating_layers");
        let dhwLayersValue = o.items.find(item => item.cname === "dhw_layers");
        let lightingLayersValue = o.items.find(item => item.cname === "lighting_layers");
        let lightingH = o.items.find(item => item.cname === "lightingHeightnum");
        let lightingT = o.items.find(item => item.cname === "lightingType");
        let ahuLayersValue = o.items.find(item => item.cname === "ahu_layers");

        $(root).find(".buildingImage").each((idx,al) => {
          if (projectNumValue?.data[idx]) {
          let projectNum = projectNumValue.data[idx].val; 
          al.setAttribute("src", "../projects/" + projectNum + "/Building.png");
          }
        });
        $(root).find(".zoneImage").each((idx,al) => {
          if (!zoneLayersValue || !zoneLayersValue.data[idx]) return;

          al.innerHTML = "";
          // A4 미리보기의 transform 배율이 이미지와 글자에 다시 적용되지 않도록 원래 레이아웃 크기를 사용한다.
          let zoneScale = Math.min(al.clientWidth / 953, al.clientHeight / 370);
          if (!Number.isFinite(zoneScale) || zoneScale <= 0) zoneScale = 1;
          zoneLayersValue.data[idx].val.forEach((layer) => {
            if (layer.s) {
              let img = document.createElement("img");
              let src = layer.s || "";
              img.setAttribute("src", /^(data:|https?:|file:)/i.test(src) ? src : "../" + src.replace(/^[/\\]+/, ""));
              img.style.position = "absolute";
              img.style.left = (layer.x / 953 * 100) + "%";
              img.style.top = (layer.y / 370 * 100) + "%";
              img.style.width = (layer.w / 953 * 100) + "%";
              img.style.height = (layer.h / 370 * 100) + "%";
              img.style.objectFit = "contain";
              img.style.objectPosition = "center";
              al.appendChild(img);
              return;
            }

            let text = document.createElement("div");
            text.textContent = layer.t || "";
            text.style.position = "absolute";
            text.style.left = (layer.x / 953 * 100) + "%";
            text.style.top = (layer.y / 370 * 100) + "%";
            text.style.width = (layer.w / 953 * 100) + "%";
            text.style.height = (layer.h / 370 * 100) + "%";
            text.style.display = "flex";
            text.style.alignItems = "center";
            text.style.justifyContent = layer.a === "center" ? "center" : "flex-start";
            text.style.boxSizing = "border-box";
            text.style.whiteSpace = "nowrap";
            text.style.overflow = "hidden";
            text.style.fontFamily = layer.box ? "나눔바른고딕, sans-serif" : "굴림, sans-serif";
            text.style.fontSize = (layer.fs * zoneScale) + "pt";
            text.style.fontWeight = layer.b ? "bold" : "normal";
            text.style.color = layer.c || "#000";
            if (layer.box) {
              text.style.backgroundColor = "#fff";
              text.style.border = "1px solid #7f7f7f";
            }
            al.appendChild(text);
          });
        });
        $(root).find(".coolingImage").each((idx,al) => {
          if (!coolingLayersValue || !coolingLayersValue.data[idx]) return;

          al.innerHTML = "";
          let coolingScale = Math.min(al.clientWidth / 977, al.clientHeight / 279);
          if (!Number.isFinite(coolingScale) || coolingScale <= 0) coolingScale = 1;
          coolingLayersValue.data[idx].val.forEach((layer) => {
            if (layer.s) {
              let img = document.createElement("img");
              let src = layer.s || "";
              img.setAttribute("src", /^(data:|https?:|file:)/i.test(src) ? src : "../" + src.replace(/^[/\\]+/, ""));
              img.style.position = "absolute";
              img.style.left = (layer.x / 977 * 100) + "%";
              img.style.top = (layer.y / 279 * 100) + "%";
              img.style.width = (layer.w / 977 * 100) + "%";
              img.style.height = (layer.h / 279 * 100) + "%";
              img.style.objectFit = "contain";
              img.style.objectPosition = "center";
              al.appendChild(img);
              return;
            }

            let text = document.createElement("div");
            text.textContent = layer.t || "";
            text.style.position = "absolute";
            text.style.left = (layer.x / 977 * 100) + "%";
            text.style.top = (layer.y / 279 * 100) + "%";
            text.style.width = (layer.w / 977 * 100) + "%";
            text.style.height = (layer.h / 279 * 100) + "%";
            text.style.display = "flex";
            text.style.alignItems = "center";
            text.style.boxSizing = "border-box";
            text.style.whiteSpace = "nowrap";
            text.style.overflow = "hidden";
            text.style.fontFamily = "나눔바른고딕, sans-serif";
            text.style.fontSize = (layer.fs * coolingScale) + "pt";
            text.style.fontWeight = layer.b ? "bold" : "normal";
            text.style.fontStyle = layer.i ? "italic" : "normal";
            text.style.color = layer.c || "#000";
            al.appendChild(text);
          });
        });
        $(root).find(".heatingImage").each((idx,al) => {
          if (!heatingLayersValue || !heatingLayersValue.data[idx]) return;

          al.innerHTML = "";
          heatingLayersValue.data[idx].val.forEach((layer) => {
            if (!layer.s) return;

            let img = document.createElement("img");
            let src = layer.s || "";
            img.setAttribute("src", /^(data:|https?:|file:)/i.test(src) ? src : "../" + src.replace(/^[/\\]+/, ""));
            img.style.position = "absolute";
            img.style.left = (layer.x / 900 * 100) + "%";
            img.style.top = (layer.y / 290 * 100) + "%";
            img.style.width = (layer.w / 900 * 100) + "%";
            img.style.height = (layer.h / 290 * 100) + "%";
            img.style.objectFit = "contain";
            img.style.objectPosition = "center";
            al.appendChild(img);
          });
        });
        $(root).find(".dhwImage").each((idx,al) => {
          if (!dhwLayersValue || !dhwLayersValue.data[idx]) return;

          al.innerHTML = "";
          dhwLayersValue.data[idx].val.forEach((layer) => {
            if (!layer.s) return;

            let img = document.createElement("img");
            let src = layer.s || "";
            img.setAttribute("src", /^(data:|https?:|file:)/i.test(src) ? src : "../" + src.replace(/^[/\\]+/, ""));
            img.style.position = "absolute";
            img.style.left = (layer.x / 900 * 100) + "%";
            img.style.top = (layer.y / 290 * 100) + "%";
            img.style.width = (layer.w / 900 * 100) + "%";
            img.style.height = (layer.h / 290 * 100) + "%";
            img.style.objectFit = "contain";
            img.style.objectPosition = "center";
            al.appendChild(img);
          });
        });
        $(root).find(".lightingImage").each((idx, al) => {
          if (!lightingLayersValue || !lightingLayersValue.data[idx]) return;

          al.innerHTML = "";
          const width = al.clientWidth, height = al.clientHeight;
          let lightingScale = Math.min(width / 500, height / 272);
          if (!Number.isFinite(lightingScale) || lightingScale <= 0) lightingScale = 1;
          let offsetX = (width - 500 * lightingScale) / 2;
          let offsetY = (height - 272 * lightingScale) / 2;

          lightingLayersValue.data[idx].val.forEach((layer) => {
            if (!layer.s) return;

            let img = document.createElement("img");
            let src = layer.s || "";
            img.setAttribute("src", /^(data:|https?:|file:)/i.test(src) ? src : "../" + src.replace(/^[/\\]+/, ""));
            img.style.position = "absolute";
            img.style.left = (offsetX + layer.x * lightingScale) + "px";
            img.style.top = (offsetY + layer.y * lightingScale) + "px";
            img.style.width = (layer.w * lightingScale) + "px";
            img.style.height = (layer.h * lightingScale) + "px";
            img.style.objectFit = "contain";
            img.style.objectPosition = "center";
            al.appendChild(img);
          });
        });
          $(root).find(".lightingHeightImage").each((idx,al) => {
            if (lightingH?.data[idx]) {
              let lightingHeight = lightingH.data[idx].val; 
              if (lightingHeight !== null) {
              al.setAttribute("src", "image/light/" + lightingHeight + ".png"); 
              }
            }
        });
          $(root).find(".lightingType").each((idx,al) => {
            if (lightingT?.data[idx]) {
              let lightingType = lightingT.data[idx].val;
              if (lightingType !== null) {
                al.setAttribute("src", "image/light/" + lightingType + ".png");
              }
            }
        });
          $(root).find(".ahuImage").each((idx,al) => {
            if (!ahuLayersValue || !ahuLayersValue.data[idx]) return;

            al.innerHTML = "";
            ahuLayersValue.data[idx].val.forEach((layer) => {
              let img = document.createElement("img");
              let src = layer.s || "";
              img.setAttribute("src", /^(data:|https?:|file:)/i.test(src) ? src : "../" + src.replace(/^[/\\]+/, ""));
              img.style.position = "absolute";
              img.style.left = (layer.x / 990 * 100) + "%";
              img.style.top = (layer.y / 365 * 100) + "%";
              img.style.width = (layer.w / 990 * 100) + "%";
              img.style.height = (layer.h / 365 * 100) + "%";
              img.style.objectFit = "contain";
              img.style.objectPosition = "center";
              al.appendChild(img);
            });
        });
}

// 일괄 인쇄도 각 레포트의 init(pages, items, chart) 형식을 그대로 사용한다.
const reports = [];
function init(pages, items, chart) {
  if (!pages.length) return false;
  reports.push({ pages, items, chart });
  return true;
}

async function printReports() {
  try {
    document.body.replaceChildren();
    const style = document.createElement("style");
    style.textContent = `
      @page { size: A4 portrait; margin: 8mm; }
      body { margin: 0; }
      @media print { body { zoom: 0.68; } }
      @media screen {
        html { background: #e5e5e5; scroll-snap-type: y mandatory; }
        body { overflow-x: hidden; }
      }`;
    document.head.appendChild(style);
    // 인쇄 배율과 용지 여백을 유지하면서 화면에는 A4 한 장을 맞춘다.
    function fitPage() {
      const width = document.documentElement.clientWidth - 12;
      const height = window.innerHeight - 12;
      const scale = Math.min(width / 210, height / 297) * 25.4 / 96 * 0.68;
      document.documentElement.style.setProperty("--page-scale", scale);
    }
    fitPage();
    window.addEventListener("resize", fitPage);
    // 짧은 휠 입력도 다음 용지로 넘기고, 연속 입력은 한 번만 처리한다.
    let lastTurn = -Infinity;
    window.addEventListener("wheel", event => {
      if (!event.deltaY || event.ctrlKey) return;
      event.preventDefault();
      if (event.timeStamp - lastTurn < 160) return;
      lastTurn = event.timeStamp;
      const page = Math.round(window.scrollY / window.innerHeight) + Math.sign(event.deltaY);
      window.scrollTo(0, page * window.innerHeight);
    }, { passive: false });
    const templates = new Map();
    let failed = "";
    for (let i = 0; i < reports.length; i++) {
      const report = reports[i];
      const section = document.createElement("section");
      if (document.body.children.length > 0) section.style.breakBefore = "page";
      document.body.appendChild(section);

      try {
        // 양식마다 중복되는 표 스타일과 데이터 인덱스를 해당 레포트 안에서만 사용한다.
        const root = document.createElement("div");
        const pageStyle = document.createElement("style");
        pageStyle.textContent = `
          @media screen {
            .preview-page { position: relative; height: 100vh; overflow: hidden; scroll-snap-align: start; scroll-snap-stop: always; }
            .preview-sheet iframe { pointer-events: none; }
            .preview-sheet {
              position: absolute; left: 50%; top: 50%; box-sizing: border-box;
              width: calc(210mm / 0.68); height: calc(297mm / 0.68); padding: calc(8mm / 0.68);
              background: white; box-shadow: 0 2px 9px #0003;
              transform: translate(-50%, -50%) scale(var(--page-scale));
            }
          }`;
        section.attachShadow({ mode: "open" }).append(pageStyle, root);
        for (let j = 0; j < report.pages.length; j++) {
          const page = report.pages[j];
          if (!templates.has(page)) {
            const response = await fetch("/print/" + page);
            if (!response.ok) throw new Error(page + " 양식을 불러올 수 없습니다.");
            templates.set(page, await response.text());
          }
          const sheet = document.createElement("div");
          const pageBox = document.createElement("div");
          pageBox.className = "preview-page";
          if (j > 0) pageBox.style.breakBefore = "page";
          sheet.className = "preview-sheet";
          sheet.innerHTML = templates.get(page);
          pageBox.appendChild(sheet);
          root.appendChild(pageBox);
        }
        fillReport(report, root);
        await Promise.all(Array.from(root.querySelectorAll(".ifrm-chart1"), async (frame, k) => {
          if (!report.chart[k]) return;
          if (frame.contentDocument?.readyState !== "complete" || frame.contentDocument.URL === "about:blank") {
            await new Promise(resolve => frame.addEventListener("load", resolve, { once: true }));
          }
          const view = frame.contentWindow;
          if (!view.Chart) throw new Error(report.pages[0] + " 차트를 불러올 수 없습니다.");
          // 기존 차트의 message 처리와 그리기를 완료한 다음 인쇄창을 연다.
          view.dispatchEvent(new MessageEvent("message", { data: { ...report.chart[k], chart: true } }));
          const canvas = view.document.querySelector("canvas");
          const chart = canvas && view.Chart.getChart(canvas);
          if (!chart) throw new Error(report.pages[0] + " 차트 데이터를 확인해 주세요.");
          chart.stop();
          chart.update("none");
        }));
        await Promise.all(Array.from(root.querySelectorAll("img"), img => img.decode().catch(() => {})));
      } catch (error) {
        // 실패한 레포트만 빼고 순번을 인쇄창에 알린다.
        console.error(error);
        section.remove();
        failed += "+" + i;
      }
    }
    await document.fonts.ready;
    fitPage();
    window.scrollTo(0, 0);
    window.chrome.webview.postMessage("complete" + failed);
  } catch (error) {
    window.chrome.webview.postMessage(error.message);
  } finally {
    reports.length = 0;
  }
}

if (new URLSearchParams(location.search).has("batch") && window.chrome?.webview) {
  window.addEventListener("load", () => window.chrome.webview.postMessage("ready"), { once: true });
}

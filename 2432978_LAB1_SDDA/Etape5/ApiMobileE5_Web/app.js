const API_BASE_URL = "https://localhost:64984";

// Constante qui = WorldCOnfig dans API
const WORLD_WIDTH = 50;
const WORLD_HEIGHT = 50;

// carte affichée 5x5, centrée sur le perso
const SQUARE_VIEW = 5;
const VISION = 2;

let personnage = null;

// used to get real loaded tiles if deplacer sends back only the around 3x3
let gridMemory = {};

//Fct au démarrage (loading)
$(function () {
  majInfosStatiques();

  // déja connecté avant (token gardé dans le navigateur)
  if (localStorage.getItem("token")) {
    chargerPersonnage();
  } else {
    afficherConnexion();
  }
});

// #region Connexion / Inscription

$("#form-login").on("submit", function (e) {
  e.preventDefault();

  connexion($("#login-email").val(), $("#login-mdp").val());
});

$("#form-register").on("submit", function (e) {
  e.preventDefault();

  const email = $("#register-email").val();
  const mdp = $("#register-mdp").val();

  appelApi(
    "POST",
    "/api/Auth/register",
    {
      email: email,
      motDePasse: mdp,
      pseudo: $("#register-pseudo").val(),
    },
    $("#auth-message"),
  ).done(function () {
    // connecte direct après l'inscription
    connexion(email, mdp);
  });
});

$("#btn-logout").on("click", function () {
  appelApi("POST", "/api/Auth/logout").always(function () {
    // le serveur garde pas le token, c'est le client qui l'oublie
    localStorage.removeItem("token");
    personnage = null;
    gridMemory = {}; //empty grid for next login
    afficherConnexion();
  });
});

function connexion(email, mdp) {
  appelApi(
    "POST",
    "/api/Auth/login",
    { email: email, motDePasse: mdp },
    $("#auth-message"),
  ).done(function (data) {
    localStorage.setItem("token", data.token);
    chargerPersonnage();
  });
}

function afficherConnexion() {
  $("#jeu").hide();
  $("#btn-logout").hide();
  $("#auth-section").show();
}

function afficherJeu() {
  $("#auth-section").hide();
  $("#jeu").show();
  $("#btn-logout").show();
}

// #endregion

// #region Personnage / Déplacement

function chargerPersonnage() {
  appelApi("GET", "/api/Personnage/self", null, $("#auth-message")).done(
    function (data) {
      afficherJeu();
      majJeu(data);
    },
  );
}

$("#btn-nord").on("click", () => deplacer("N"));
$("#btn-sud").on("click", () => deplacer("S"));
$("#btn-est").on("click", () => deplacer("E"));
$("#btn-ouest").on("click", () => deplacer("O"));
$("#btn-actualiser").on("click", () => chargerPersonnage());

function deplacer(direction) {
  appelApi(
    "POST",
    "/api/Personnage/deplacer",
    { direction: direction },
    $("#deplacement-message"),
  ).done(function (data) {
    moveMsg(data,direction);
    majJeu(data);
  });
}

// data = { joueur, tuiles, centreX, centreY }
function majJeu(data) {
  personnage = data.joueur;

  $("#perso-nom").text(personnage.nom);
  $("#perso-niveau").text(personnage.niveau);
  $("#perso-xp").text(personnage.experience);
  $("#perso-pv").text(`${personnage.pointsVie} / ${personnage.pointsVieMax}`);
  $("#perso-force").text(personnage.force);
  $("#perso-defense").text(personnage.defense);
  $("#perso-pos").text(`(${personnage.positionX}, ${personnage.positionY})`);
  $("#respawn-pos").text(`(${personnage.spawnTownX}, ${personnage.spawnTownY})`);
  $("#posTop").text(`(${personnage.positionX}, ${personnage.positionY})`);

  dessinerCarte(data.tuiles);
  majInfosStatiques();
}

function moveMsg(data)
{
  if (data.combat)
  {
    let msg = "";
    //TODO: not hardcode
    //enum txtResult = text dans JsonConverter dans l'api
    switch (data.combat.txtResult) {
    case "Victoire":
      msg = `⚔️ Monstre vaincu ! 💘 -${data.combat.playerDmg} PV, 💠 +${data.combat.xpGain} XP`;
      break;
  
      case "Defaite":
      msg = `⚔️ Défaite... 🏥Vous avez été téléporté au points de réapparition.`;
      break;

      default:
      msg = `⚔️ Combat Indécis ! 💘: -${data.combat.playerDmg} PV,  🏹: ${data.combat.monsterDmg} PV infligés. ❤️‍🩹👹: ${data.combat.monsterHpLeft} PV restants.`;
      break;
    }
    $("#deplacement-message").text(msg);
  }   
}
// #endregion

// #region Carte

function dessinerCarte(tuiles) {
  //save les nouvelles tuiles en ecrasant anciennes infos
  tuiles.forEach((t) => (gridMemory[`${t.x},${t.y}`] = t));

  $("#map-grid").empty();

  for (
    let y = personnage.positionY - VISION;
    y <= personnage.positionY + VISION;
    y++
  ) {
    for (
      let x = personnage.positionX - VISION;
      x <= personnage.positionX + VISION;
      x++
    ) {
      const $tuile = creerTuile(x, y);

      if (x === personnage.positionX && y === personnage.positionY) {
        $tuile.addClass("tile-perso");
      }

      //get tile from real memory not only loaded visible ones
      const data = gridMemory[`${x},${y}`];
      if (data) {
        afficherTuile($tuile, data);
      }
    }
  }
}

$("#map-grid").on("click", ".tile", function () {
  const $tuile = $(this);
  const x = $tuile.data("x");
  const y = $tuile.data("y");

  if ($tuile.hasClass("tile-vide")) return;

  if ($tuile.hasClass("tile-loaded")) {
    afficherSelection($tuile.data("tuileInfo"), x, y);
  } else {
    explorerTuile(x, y, $tuile);
  }
});

function explorerTuile(x, y, $tuile) {
  appelApi(
    "POST",
    `/api/Personnage/explorer/${x}/${y}`,
    null,
    $("#deplacement-message"),
  ).done(function (data) {
    //Assign newly discovered tile to memory
    gridMemory[`${x},${y}`] = data;
    afficherTuile($tuile, data);
    afficherSelection(data, x, y);
  });
}

function creerTuile(x, y) {
  let $tuile = $("<button> </button>");
  $tuile.addClass("tile tile-unloaded");
  $tuile.attr("data-x", x);
  $tuile.attr("data-y", y);
  $tuile.text("?");

  // case hors du monde
  if (x < 0 || x >= WORLD_WIDTH || y < 0 || y >= WORLD_HEIGHT) {
    $tuile.addClass("tile-vide").text("");
  }

  $tuile.appendTo("#map-grid");
  return $tuile;
}

function afficherTuile($tuile, data) {
  $tuile.data("tuileInfo", data);
  $tuile.removeClass("tile-unloaded").addClass("tile-loaded");
  majTuilesChargees();

  if (data.imgUrl) {
    const $img = $("<img>", {
      src: API_BASE_URL + data.imgUrl,
      alt: `${data.description} ${data.typeTxt}`,
      class: "tile-img",
    });
    $tuile.empty().append($img);
  } else {
    //fallback img not working
    $tuile.text(data.typeTxt);
  }

  if (data.monstre)
  {
    const $img = $("<img>", {
      src: data.monstre.spriteUrl,
      alt: `${data.monstre.nom}`,
      class: "monster-img",
      title: `⚔️ #${data.monstre.monstreId} | ${data.monstre.nom} - 💠${data.monstre.niveau}`
    });
    $tuile.append($img);
  }
  }

function afficherSelection(data, x, y) {
  $("#tuile-pos-value").text(`(${x}, ${y})`);
  $("#tuile-type-value").text(data.typeTxt);
  $("#tuile-passable-value").text(data.isTraversable ? "✅" : "❌");
  $("#tuile-desc-value").text(
    data.description || `Tuile ${data.typeTxt} en position (${x},${y})`,
  );

  //load & show monster info if on tile, else hide all
  const m = data.monstre;
  selMonster = m; //assign to simulate
  if (m) {
    $("#side-m-img").attr({ src: m.spriteUrl, alt: m.nom });
    $("#side-m-name-value").text(m.nom);
    $("#side-m-lvl-value").text(m.niveau);
    $("#side-m-hp-value").text(`${m.currentHP} / ${m.pointsVieMax}`);
    $("#side-m-att-value").text(m.attaque);
    $("#side-m-def-value").text(m.defense);
    $("#side-m-xp-value").text(`+${m.experienceDonnee} XP`);
    $("#side-monstre").show();
  } else {
    $("#side-monstre").hide();
  }
}

// #endregion

// #region Infos

function majInfosStatiques() {
  $("#info-taille-value").text(`${WORLD_WIDTH} × ${WORLD_HEIGHT}`);
  $("#info-zone-value").text(`${SQUARE_VIEW}x${SQUARE_VIEW} tuiles`);

  if (personnage) {
    $("#zone-affiche").html(
      `<strong>Zone: (${personnage.positionX - VISION},${personnage.positionY - VISION})➡️(${personnage.positionX + VISION},${personnage.positionY + VISION})</strong>`,
    );
  }
  majTuilesChargees();
}

function majTuilesChargees() {
  $("#info-chargees-value").text(
    `${$(".tile-loaded").length} / ${SQUARE_VIEW * SQUARE_VIEW}`,
  );
}

function majStatutApi(ok) {
  $("#info-status-value")
    .text(ok ? "Connecté" : "Hors ligne")
    .css("color", ok ? "limegreen" : "red");
}

// #endregion

// #region fight sim

let selMonster = null;

$("#btn-simulateur").on("click", () => $("#simulateur").toggle());

//seed with last selected monster
$("#btn-sim-charger").on("click", function () {
  if (!selMonster) {
    $("#sim-res").text("Sélectionnez un monstre avant tout!");
    return;
  }
  $("#sim-pv").val(selMonster.currentHP);
  $("#sim-att").val(selMonster.attaque);
  $("#sim-def").val(selMonster.defense);
});

$("#btn-sim-lancer").on("click", function () {
  if (!personnage) return;

  const pvMonstre = Number($("#sim-pv").val());
  const attMonstre = Number($("#sim-att").val());
  const defMonstre = Number($("#sim-def").val());

  //(force - defense) * facteur, min 0
  const dmg = (f, d, facteur) => Math.max(0, Math.floor((f - d) * facteur));

  //facteur min 0.8 et max 1.25
  const auMonstreMin = dmg(personnage.force, defMonstre, 0.8);
  const auMonstreMax = dmg(personnage.force, defMonstre, 1.25);
  const auJoueurMin = dmg(attMonstre, personnage.defense, 0.8);
  const auJoueurMax = dmg(attMonstre, personnage.defense, 1.25);

  let res = "Indécis (Personne ne mourra en 1 coup)";
  if (auMonstreMin >= pvMonstre) res = "Victoire certaine";
  else if (auMonstreMax >= pvMonstre) res = "Victoire possible";
  else if (auJoueurMax >= personnage.pointsVie) res = "Défaite possible";

  $("#sim-res").html(
    `Vous infligez: ${auMonstreMin} à ${auMonstreMax}<br>` +
      `Vous recevez: ${auJoueurMin} à ${auJoueurMax}<br>` +
      `<strong>${res}</strong>`,
  );
});

// #endregion

// #region Theme

//click changes theme with bootstrap
$("#btn-theme").on("click", function () {
  const nouveau = $("html").attr("data-bs-theme") === "dark" ? "light" : "dark";
  $("html").attr("data-bs-theme", nouveau);
  $(this).text(nouveau === "dark" ? "☀️" : "🌙");
});

// #endregion

// #region Appels API

// tous les appels passent ici pour ajouter le token
function appelApi(method, url, body, $msgObj) {
  const token = localStorage.getItem("token");

  return $.ajax({
    method: method,
    url: API_BASE_URL + url,
    contentType: "application/json",
    data: body ? JSON.stringify(body) : undefined,
    headers: token ? { Authorization: `Bearer ${token}` } : {},
  })
    .done(function () {
      majStatutApi(true);
      if ($msgObj) {
        $msgObj.text("");
      }
    })
    .fail(function (xhr) {
      majStatutApi(xhr.status !== 0);

      // token expiré ou invalide = retour à la connexion
      if (xhr.status === 401 && token) {
        $("auth-message").text(
          "Votre connexion a expirée, veuillez vous reconnecter.",
        );
        localStorage.removeItem("token");
        afficherConnexion();
      }

      if ($msgObj) {
        $msgObj.text(messageErreur(xhr));
      }
    });
}

function messageErreur(xhr) {
  if (xhr.responseJSON && xhr.responseJSON.message)
    return xhr.responseJSON.message;

  // erreurs de validation du model ([Required], [MinLength], ...)
  if (xhr.responseJSON && xhr.responseJSON.errors) {
    return Object.values(xhr.responseJSON.errors).flat().join(" ");
  }

  if (xhr.status === 0) return "API inaccessible.";
  return "Erreur " + xhr.status;
}

// #endregion

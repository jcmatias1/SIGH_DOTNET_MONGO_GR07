// =============================================================================
// SEED_GR07.js  -  Datos iniciales del SIGH en MongoDB (respaldo)
// Hospital General Monster Salud - Taller Login + CRUD Java con MongoDB - GR07
// Base de datos: bd_monster_gr07
//
// NOTA: no es obligatorio ejecutarlo. Al arrancar la aplicación (NetBeans > Run),
//       DatosInicialesConfig crea la base, las colecciones y estos mismos datos.
//
// COMO USARLO:
//   MongoDB Compass > conexión mongodb://localhost:27017/ > botón "Open MongoDB shell"
//   > pegar todo este contenido y presionar Enter.
//   o en terminal:  mongosh "mongodb://localhost:27017/" --file SEED_GR07.js
//
// Es idempotente: usa updateOne + upsert + $setOnInsert (equivale a INSERT IGNORE),
// se puede ejecutar varias veces sin duplicar ni sobrescribir datos.
//
// Convención: cada TABLA de MySQL es una COLECCIÓN con el mismo nombre y cada
// COLUMNA un campo con el mismo nombre. La clave primaria va en _id.
// =============================================================================

db = db.getSiblingDB("bd_monster_gr07");
print("=== Seed de bd_monster_gr07 ===");

const AHORA = new Date();
// SHA-256 de "Monster2026" (contraseña de los usuarios de prueba)
const HASH_MONSTER2026 = "eae5f19894f1c02d982e2df6434b2dcbf4844a6afa52b96bd2fac1dc6c6ede38";

function upsert(coleccion, id, campos) {
    db.getCollection(coleccion).updateOne(
        { _id: id },
        { $setOnInsert: campos },
        { upsert: true }
    );
}

// ---------------------------------------------------------------- Catálogos
print("-- XEEST_ESTAD (estados de cuenta)");
[["A", "ACTIVO"], ["I", "INACTIVO"], ["B", "BLOQUEADO"]]
    .forEach(([c, d]) => upsert("XEEST_ESTAD", c, { XEEST_DESCRI: d }));

print("-- PEGEN_GENER (géneros)");
[["M", "Masculino"], ["F", "Femenino"]]
    .forEach(([c, d]) => upsert("PEGEN_GENER", c, { PEGEN_DESCRI: d }));

print("-- PEESC_ESTCI (estados civiles)");
[["S", "Soltero/a"], ["C", "Casado/a"], ["D", "Divorciado/a"], ["V", "Viudo/a"], ["U", "Unión de hecho"]]
    .forEach(([c, d]) => upsert("PEESC_ESTCI", c, { PEESC_DESCRI: d }));

print("-- PETSA_TIPSA (tipos de sangre)");
["A+", "A-", "B+", "B-", "AB+", "AB-", "O+", "O-"]
    .forEach(t => upsert("PETSA_TIPSA", t, { PETSA_DESCRI: t }));

print("-- PENIV_NIVEL (niveles de estudio)");
[["1", "Bachillerato"], ["2", "Técnico / Tecnológico"], ["3", "Tercer nivel"], ["4", "Cuarto nivel"]]
    .forEach(([c, d]) => upsert("PENIV_NIVEL", c, { PENIV_DESCRI: d }));

print("-- PEPAR_PAREN (parentescos)");
[["P", "Padre"], ["M", "Madre"], ["C", "Cónyuge"], ["H", "Hijo/a"], ["E", "Hermano/a"], ["O", "Otro"]]
    .forEach(([c, d]) => upsert("PEPAR_PAREN", c, { PEPAR_DESCRI: d }));

// ------------------------------------------------ Departamentos y cargos
print("-- PEDEP_DEPAR (departamentos)");
[["ADM", "Administración"], ["CEX", "Consulta externa"], ["EME", "Emergencia"],
 ["HOS", "Hospitalización"], ["LAB", "Laboratorio"], ["IMA", "Imagenología"],
 ["FAR", "Farmacia"], ["QUI", "Quirófano"], ["FAC", "Facturación"]]
    .forEach(([c, d]) => upsert("PEDEP_DEPAR", c, { PEDEP_DESCRI: d }));

print("-- PECAR_CARGO (cargos: _id compuesto departamento + cargo)");
[["ADM", "ADS", "Administrador de sistemas"], ["CEX", "MED", "Médico"],
 ["HOS", "ENF", "Enfermero/a"], ["FAR", "FAR", "Farmacéutico/a"]]
    .forEach(([dep, car, d]) => upsert("PECAR_CARGO",
        { PEDEP_CODIGO: dep, PECAR_CODIGO: car },
        { PEDEP_CODIGO: dep, PECAR_DESCRI: d }));

// ---------------------------------------------------------------- Empleados
print("-- PEEMP_EMPLE (empleados)");
[
 ["EMP0000001", "M", "C", "ADM", "ADS", "1712345678", "PEREZ LOPEZ", "JUAN CARLOS", "1988-04-12", "jperez@monstersalud.ec", "0991234567", "Av. Amazonas N24-15, Quito", null],
 ["EMP0000002", "F", "S", "CEX", "MED", "1723456789", "TORRES VACA", "MARIA JOSE", "1990-09-03", "mtorres@monstersalud.ec", "0987654321", "Calle Rio Coca E5-20, Quito", "MSP-17-04521"],
 ["EMP0000003", "F", "C", "HOS", "ENF", "1734567890", "GUERRERO PAZ", "ANA LUCIA", "1993-01-25", "aguerrero@monstersalud.ec", "0976543210", "Av. 6 de Diciembre, Quito", "MSP-17-08830"],
 ["EMP0000004", "M", "S", "FAR", "FAR", "1745678901", "ANDRADE SALAZAR", "LUIS FERNANDO", "1985-11-30", "landrade@monstersalud.ec", "0965432109", "Sangolqui, Pichincha", "MSP-17-01177"],
 // sin cuenta de usuario, para probar «Nuevo usuario»
 ["EMP0000005", "F", "S", "CEX", "MED", "1756789012", "MORALES CEVALLOS", "DIANA CAROLINA", "1991-06-14", "dmorales@monstersalud.ec", "0954321098", "Cumbaya, Quito", "MSP-17-06612"],
 ["EMP0000006", "M", "C", "HOS", "ENF", "1767890123", "CHAVEZ ORTIZ", "PABLO ANDRES", "1995-02-08", "pchavez@monstersalud.ec", "0943210987", "Conocoto, Quito", "MSP-17-09105"]
].forEach(([cod, gen, esc, dep, car, ced, ape, nom, fec, mail, tel, dir, reg]) => {
    const doc = {
        PEGEN_CODIGO: gen, PEESC_CODIGO: esc, PEDEP_CODIGO: dep, PECAR_CODIGO: car,
        PEEMP_CEDULA: ced, PEEMP_APELLI: ape, PEEMP_NOMBRE: nom,
        PEEMP_FECNAC: new Date(fec + "T05:00:00Z"),   // 00:00 en Ecuador (UTC-5)
        PEEMP_EMAIL: mail, PEEMP_TELEFO: tel, PEEMP_DIRECC: dir, PEEMP_ESTADO: "A"
    };
    if (reg) doc.PEEMP_REGPRO = reg;
    upsert("PEEMP_EMPLE", cod, doc);
});

// ---------------------------------------------------------------- Seguridad
print("-- XEPER_PERFI (perfiles)");
[["ADM", "ADMINISTRADOR DEL SISTEMA", "Gestiona usuarios, perfiles, opciones y auditoría"],
 ["MED", "MEDICO", "Atiende consultas, emite recetas y ordena exámenes"],
 ["ENF", "ENFERMERO", "Registra signos vitales y apoya la atención"],
 ["FAR", "FARMACEUTICO", "Dispensa recetas y controla inventario"]]
    .forEach(([c, d, o]) => upsert("XEPER_PERFI", c, { XEPER_DESCRI: d, XEPER_OBSERV: o }));

print("-- XEUSU_USUAR (usuarios, contraseña Monster2026)");
[["admin", "EMP0000001", "Administrador del SIGH"],
 ["mtorres", "EMP0000002", "Dra. María José Torres - Medicina General"],
 ["aguerrero", "EMP0000003", "Lcda. Ana Guerrero - Enfermería"],
 ["landrade", "EMP0000004", "Q.F. Luis Andrade - Farmacia"]]
    .forEach(([u, emp, firma]) => upsert("XEUSU_USUAR", u, {
        XEUSU_PASSWO: HASH_MONSTER2026, XEUSU_INTFAL: NumberInt(0), XEUSU_FECCRE: AHORA,
        XEUSU_PIEFIR: firma, PEEMP_CODIGO: emp, XEEST_CODIGO: "A"
    }));

print("-- XEUXP_USUPE (perfil de cada usuario)");
[["admin", "ADM"], ["mtorres", "MED"], ["aguerrero", "ENF"], ["landrade", "FAR"]]
    .forEach(([u, p]) => upsert("XEUXP_USUPE",
        { XEUSU_CODIGO: u, XEPER_CODIGO: p },
        { XEUSU_CODIGO: u, XEPER_CODIGO: p, XEUXP_FECASI: AHORA }));

print("-- XESIS_SISTE (sistemas)");
[["SEG", "SEGURIDAD"], ["PER", "PERSONAL"]]
    .forEach(([c, d]) => upsert("XESIS_SISTE", c, { XESIS_DESCRI: d }));

print("-- XEOPC_OPCIO (opciones del menú)");
[["S001", "SEG", "Administrar usuarios", "/seguridad/usuarios"],
 ["S002", "SEG", "Administrar perfiles", "/seguridad/perfiles"],
 ["S003", "SEG", "Consultar auditoría", "/seguridad/auditoria"],
 ["P001", "PER", "Administrar departamentos", "/personal/departamentos"],
 ["P002", "PER", "Administrar cargos", "/personal/cargos"],
 ["P003", "PER", "Mantenimiento de empleados", "/personal/empleados"]]
    .forEach(([c, s, d, url]) => upsert("XEOPC_OPCIO", c, { XEOPC_DESCRI: d, XEOPC_URL: url, XESIS_CODIGO: s }));

print("-- XEOXP_OPCPE (opciones del perfil ADM)");
["S001", "S002", "S003", "P001", "P002", "P003"]
    .forEach(op => upsert("XEOXP_OPCPE",
        { XEPER_CODIGO: "ADM", XEOPC_CODIGO: op },
        { XEPER_CODIGO: "ADM", XEOPC_CODIGO: op, XEOXP_FECASI: AHORA }));

// Índice único del token de recuperación (UNIQUE KEY AK_XEREC_TOKEN en MySQL)
db.XEREC_RECUP.createIndex({ XEREC_TOKEN: 1 }, { unique: true, name: "AK_XEREC_TOKEN" });

// ---------------------------------------------------------------- Consultas de verificación
print("=== Colecciones creadas ===");
db.getCollectionNames().sort().forEach(c => print("  " + c + ": " + db.getCollection(c).countDocuments() + " documentos"));
print("=== Departamentos ===");
db.PEDEP_DEPAR.find().sort({ PEDEP_DESCRI: 1 }).forEach(d => print("  " + d._id + " - " + d.PEDEP_DESCRI));

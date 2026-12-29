/*
 * Amica Cloud API
 *
 * L'Amica Cloud API fornisce accesso programmatico a tutti i dati aziendali gestiti da [Amica 20](https://gestionaleamica.com). Supporta il ciclo completo di documenti, fatture, magazzino, contabilità e anagrafiche. Per guide e documentazione completa, visitare [amica.dev](https://amica.dev/).  ## Autenticazione  Tutte le richieste API richiedono un token OAuth 2.0 Bearer valido, da includere nell'header `Authorization`:  ``` Authorization: Bearer <token> ```  ### Registra la tua app  Per integrare l'Amica Cloud API registra la tua applicazione sull'[**App Store di Amica**](https://apps.amica20.it). Al termine della registrazione ottieni una coppia di credenziali OAuth 2.0 — `client_id` e `client_secret` (il secret è mostrato **una sola volta**) — e scegli gli **scope** e il **flusso di autenticazione** desiderati.  ### Scegli il flusso  La scelta dipende da **come** la tua applicazione si autentica:  - C'è un **utente** che può accedere via browser (web app, SPA, app mobile)? → **Authorization Code con PKCE**. - È un **servizio headless** (backend, batch, integrazione server-to-server) di una **singola azienda**, senza un utente che effettua il login? → **Client Credentials**.  #### Authorization Code con PKCE  Consigliato per le app che operano per conto di un utente Amica ed è l'**unico flusso disponibile per le app pubblicate sul marketplace**. Una sola registrazione serve un numero qualsiasi di aziende: ogni utente autorizza la tua app per la propria azienda tramite la pagina di consenso dell'identity provider, e il token riceve automaticamente il contesto di quell'azienda. La tua app riceve un `code` da scambiare con un access token.  ``` GET  {identity-provider}/connect/authorize?response_type=code&client_id=<client_id>&redirect_uri=<redirect_uri>&scope=openid%20read%20write%20documenti&code_challenge=<challenge>&code_challenge_method=S256 POST {identity-provider}/connect/token      grant_type=authorization_code&code=<code>&code_verifier=<verifier>&client_id=<client_id>&client_secret=<client_secret>&redirect_uri=<redirect_uri> ```  #### Client Credentials  Per integrazioni **server-to-server** senza utente interattivo. Disponibile solo per le **app private**, non per quelle pubblicate sul marketplace. Un'app Client Credentials è **legata a una singola azienda** — quella dell'utente che la registra — e il token ne riceve automaticamente il contesto. Per servire un'azienda diversa serve una registrazione separata; se devi distribuire la stessa app a più aziende usa invece **Authorization Code**.  ``` POST {identity-provider}/connect/token Content-Type: application/x-www-form-urlencoded  grant_type=client_credentials&client_id=<client_id>&client_secret=<client_secret>&scope=comune read write documenti ```  > **Importante:** non includere lo scope `openid` (né `profile`/`email`) in questo flusso. `openid` attiva OpenID Connect — richiede un utente che effettua il login e l'emissione di un ID token — cosa che un flusso server-to-server non prevede: la richiesta viene rifiutata con l'errore `Client cannot request OpenID scopes in client credentials flow`. Indica solo gli scope di risorsa (`comune`, `magazzino`, `documenti`, `contabilita`, ed eventualmente `read`/`write`).  In entrambi i casi la risposta contiene l'`access_token` (JWT con `aud: amica-cloud`) da usare nelle chiamate successive finché non scade (`expires_in`), dopodiché va richiesto un nuovo token. Ogni token contiene uno o più **scope** che determinano le aree accessibili (vedi sotto). Dalla [API Reference](https://amica.dev) è possibile incollare un access token per provare gli endpoint direttamente dal browser.  ## Scope di autorizzazione  L'accesso agli endpoint è governato dagli scope presenti nel token OAuth:  | Scope | Descrizione | |-|-| | `comune` | Anagrafiche: contatti, indirizzi, nazioni, valute, modalità di pagamento, ecc. | | `magazzino` | Magazzino: articoli, listini, movimenti di magazzino, giacenze, distinte base. | | `contabilita` | Contabilità: registrazioni contabili, scadenze, castelletti IVA, fatture elettroniche XML. | | `documenti` | Documenti: fatture, note di credito, DDT, ordini, preventivi, proforma ed emissione. |  Una richiesta verso un endpoint non coperto dallo scope del token riceverà una risposta `403 Forbidden`.  ## Company ID  La maggior parte degli endpoint è relativa a una specifica azienda e segue il pattern:  ``` /api/v3/{companyId}/risorsa ```  Il `companyId` è l'identificativo univoco di ciascun database aziendale. Usare l'endpoint `GET /api/v3/config/Azienda` per ottenere l'elenco delle aziende disponibili.  ## Paginazione  Gli endpoint che restituiscono liste supportano la paginazione tramite query parameter:  | Parametro | Descrizione | |-|-| | `Skip` | Numero di elementi da saltare dall'inizio del set di risultati. | | `Take` | Numero di elementi da includere nella risposta. |  La risposta include due header:  | Header | Descrizione | |-|-| | `X-Read-TotalCount` | Numero totale di elementi che soddisfano il filtro corrente. | | `X-Read-Count` | Numero di elementi effettivamente restituiti nel body della risposta. |  ## Ordinamento e filtri  Gli endpoint lista accettano parametri aggiuntivi:  | Parametro | Descrizione | |-|-| | `Order` | Lista di proprietà per l'ordinamento, separate da virgola. Un segno meno (`-`) prima del nome indica ordine discendente. Es. `-RagioneSociale1,Citta`. | | `Filter` | Condizioni di ricerca: lista di espressioni separate da virgola, ciascuna formata da nome campo, operatore, valore ed eventuale connettore logico. Operatori: `$eq`, `$ne`, `$gt`, `$lt`, `$lte`, `$gte`, `$ct` (contiene), `$nct`, `$sw` (inizia con), `$ew` (finisce con). Connettori: `$and` (default, omissibile) e `$or`; le sotto-query si racchiudono tra `[]`. Es. `RagioneSociale1 $ct acme $or, Fido $gt 1000`. | | `SkipTotalCount` | Se `true`, l'header `X-Read-TotalCount` viene omesso dalla risposta: migliori prestazioni a scapito del conteggio totale. Default `false`. |  ## Espansione oggetti correlati  Gli endpoint singoli e lista supportano il parametro `Expand`. Quando fornito, gli oggetti correlati vengono inclusi inline nella risposta anziché restituiti come riferimenti. È possibile specificare espansioni multiple separate da virgola.  ## Gestione errori  L'API usa codici di stato HTTP standard e restituisce [RFC 7807](https://tools.ietf.org/html/rfc7807) Problem Details in caso di errore:  | Codice | Significato | |-|-| | `400` | Bad Request — validazione fallita o parametro obbligatorio mancante. | | `401` | Unauthorized — token mancante o scaduto. | | `403` | Forbidden — accesso negato (vedi sotto le possibili cause). | | `404` | Not Found — la risorsa richiesta non esiste. | | `409` | Conflict — conflitto di concorrenza. | | `422` | Unprocessable Entity — entità non processabile (es. token di concorrenza obsoleto). |  Un `403` può avere tre cause; nelle ultime due il campo `code` della risposta indica quale:  - il token non possiede lo scope richiesto dall'endpoint; - `code: cloud_not_active` — l'account lavora con una connessione locale e la Cloud API non espone i suoi dati. Per attivare il servizio cloud contatta l'assistenza, poi richiedi un nuovo token: lo stato del servizio è letto al rilascio del token; - `code: company_license_not_active` — la licenza dell'azienda indicata nel percorso è scaduta o non è attiva. Le altre aziende con licenza attiva restano accessibili.  Il motivo dell'errore è sempre nel campo `detail`. Ogni risposta di errore riporta inoltre `overridable`: quando vale `true`, l'errore di validazione è *forzabile* e basta ripetere la stessa richiesta aggiungendo `validationOverride=true` alla query string perché il servizio la accetti. È il caso delle anomalie formali su dati reali — la partita IVA di un fornitore estero, per esempio — che il cliente ha comunque bisogno di registrare.  ## Controllo della concorrenza  Le entità contengono una proprietà `ConcurrencyToken`. Quando si aggiorna un'entità tramite `PUT`, il token nel body della richiesta viene confrontato con il valore memorizzato. Se differiscono, viene restituito un `422 Unprocessable Entity`. Usare sempre l'ultimo token ricevuto da una risposta `GET` o `POST`. 
 *
 * The version of the OpenAPI document: 3.3.10
 * Contact: assistenza@gestionaleamica.com
 * Generated by: https://github.com/openapitools/openapi-generator.git
 */


using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.IO;
using System.Runtime.Serialization;
using System.Text;
using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using System.ComponentModel.DataAnnotations;
using OpenAPIDateConverter = Amica.Sdk.Client.OpenAPIDateConverter;

namespace Amica.Sdk.Model
{
    /// <summary>
    /// Opzioni di ricerca degli articoli.
    /// </summary>
    [DataContract(Name = "RicercaArticolo")]
    public partial class RicercaArticolo : IValidatableObject
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="RicercaArticolo" /> class.
        /// </summary>
        /// <param name="id">Identificativo univoco..</param>
        /// <param name="concurrencyToken">Il token di concorrenza implementa il controllo di concorrenza ottimistica: a ogni operazione di aggiornamento o cancellazione il valore del token sul database viene confrontato con quello sull&#39;entità. Se i valori coincidono, l&#39;operazione viene eseguita; se differiscono, si assume che un altro utente abbia effettuato una scrittura nel frattempo e l&#39;aggiornamento viene rifiutato..</param>
        /// <param name="venditeCampo1">Campo di ricerca preferito per gli articoli in vendita..</param>
        /// <param name="venditeCampo2">Secondo campo di ricerca per gli articoli in vendita..</param>
        /// <param name="venditeCampo3">Terzo campo di ricerca per gli articoli in vendita..</param>
        /// <param name="venditeCampo4">Quarto campo di ricerca per gli articoli in vendita..</param>
        /// <param name="acquistiCampo1">Campo di ricerca preferito per gli articoli in acquisto..</param>
        /// <param name="acquistiCampo2">Secondo campo di ricerca per gli articoli in acquisto..</param>
        /// <param name="acquistiCampo3">Terzo campo di ricerca per gli articoli in acquisto..</param>
        /// <param name="acquistiCampo4">Quarto campo di ricerca per gli articoli in acquisto..</param>
        public RicercaArticolo(int id = default(int), int concurrencyToken = default(int), string venditeCampo1 = default(string), string venditeCampo2 = default(string), string venditeCampo3 = default(string), string venditeCampo4 = default(string), string acquistiCampo1 = default(string), string acquistiCampo2 = default(string), string acquistiCampo3 = default(string), string acquistiCampo4 = default(string))
        {
            this.Id = id;
            this.ConcurrencyToken = concurrencyToken;
            this.VenditeCampo1 = venditeCampo1;
            this.VenditeCampo2 = venditeCampo2;
            this.VenditeCampo3 = venditeCampo3;
            this.VenditeCampo4 = venditeCampo4;
            this.AcquistiCampo1 = acquistiCampo1;
            this.AcquistiCampo2 = acquistiCampo2;
            this.AcquistiCampo3 = acquistiCampo3;
            this.AcquistiCampo4 = acquistiCampo4;
        }

        /// <summary>
        /// Identificativo univoco.
        /// </summary>
        /// <value>Identificativo univoco.</value>
        /*
        <example>1</example>
        */
        [DataMember(Name = "id", EmitDefaultValue = false)]
        public int Id { get; set; }

        /// <summary>
        /// Il token di concorrenza implementa il controllo di concorrenza ottimistica: a ogni operazione di aggiornamento o cancellazione il valore del token sul database viene confrontato con quello sull&#39;entità. Se i valori coincidono, l&#39;operazione viene eseguita; se differiscono, si assume che un altro utente abbia effettuato una scrittura nel frattempo e l&#39;aggiornamento viene rifiutato.
        /// </summary>
        /// <value>Il token di concorrenza implementa il controllo di concorrenza ottimistica: a ogni operazione di aggiornamento o cancellazione il valore del token sul database viene confrontato con quello sull&#39;entità. Se i valori coincidono, l&#39;operazione viene eseguita; se differiscono, si assume che un altro utente abbia effettuato una scrittura nel frattempo e l&#39;aggiornamento viene rifiutato.</value>
        /*
        <example>12345</example>
        */
        [DataMember(Name = "concurrencyToken", EmitDefaultValue = false)]
        public int ConcurrencyToken { get; set; }

        /// <summary>
        /// Campo di ricerca preferito per gli articoli in vendita.
        /// </summary>
        /// <value>Campo di ricerca preferito per gli articoli in vendita.</value>
        /*
        <example>Codice</example>
        */
        [DataMember(Name = "venditeCampo1", EmitDefaultValue = true)]
        public string VenditeCampo1 { get; set; }

        /// <summary>
        /// Secondo campo di ricerca per gli articoli in vendita.
        /// </summary>
        /// <value>Secondo campo di ricerca per gli articoli in vendita.</value>
        /*
        <example>Descrizione</example>
        */
        [DataMember(Name = "venditeCampo2", EmitDefaultValue = true)]
        public string VenditeCampo2 { get; set; }

        /// <summary>
        /// Terzo campo di ricerca per gli articoli in vendita.
        /// </summary>
        /// <value>Terzo campo di ricerca per gli articoli in vendita.</value>
        /*
        <example>CodiceABarre</example>
        */
        [DataMember(Name = "venditeCampo3", EmitDefaultValue = true)]
        public string VenditeCampo3 { get; set; }

        /// <summary>
        /// Quarto campo di ricerca per gli articoli in vendita.
        /// </summary>
        /// <value>Quarto campo di ricerca per gli articoli in vendita.</value>
        /*
        <example>CodiceFornitore</example>
        */
        [DataMember(Name = "venditeCampo4", EmitDefaultValue = true)]
        public string VenditeCampo4 { get; set; }

        /// <summary>
        /// Campo di ricerca preferito per gli articoli in acquisto.
        /// </summary>
        /// <value>Campo di ricerca preferito per gli articoli in acquisto.</value>
        /*
        <example>Codice</example>
        */
        [DataMember(Name = "acquistiCampo1", EmitDefaultValue = true)]
        public string AcquistiCampo1 { get; set; }

        /// <summary>
        /// Secondo campo di ricerca per gli articoli in acquisto.
        /// </summary>
        /// <value>Secondo campo di ricerca per gli articoli in acquisto.</value>
        /*
        <example>Descrizione</example>
        */
        [DataMember(Name = "acquistiCampo2", EmitDefaultValue = true)]
        public string AcquistiCampo2 { get; set; }

        /// <summary>
        /// Terzo campo di ricerca per gli articoli in acquisto.
        /// </summary>
        /// <value>Terzo campo di ricerca per gli articoli in acquisto.</value>
        /*
        <example>CodiceABarre</example>
        */
        [DataMember(Name = "acquistiCampo3", EmitDefaultValue = true)]
        public string AcquistiCampo3 { get; set; }

        /// <summary>
        /// Quarto campo di ricerca per gli articoli in acquisto.
        /// </summary>
        /// <value>Quarto campo di ricerca per gli articoli in acquisto.</value>
        /*
        <example>CodiceFornitore</example>
        */
        [DataMember(Name = "acquistiCampo4", EmitDefaultValue = true)]
        public string AcquistiCampo4 { get; set; }

        /// <summary>
        /// Returns the string presentation of the object
        /// </summary>
        /// <returns>String presentation of the object</returns>
        public override string ToString()
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("class RicercaArticolo {\n");
            sb.Append("  Id: ").Append(Id).Append("\n");
            sb.Append("  ConcurrencyToken: ").Append(ConcurrencyToken).Append("\n");
            sb.Append("  VenditeCampo1: ").Append(VenditeCampo1).Append("\n");
            sb.Append("  VenditeCampo2: ").Append(VenditeCampo2).Append("\n");
            sb.Append("  VenditeCampo3: ").Append(VenditeCampo3).Append("\n");
            sb.Append("  VenditeCampo4: ").Append(VenditeCampo4).Append("\n");
            sb.Append("  AcquistiCampo1: ").Append(AcquistiCampo1).Append("\n");
            sb.Append("  AcquistiCampo2: ").Append(AcquistiCampo2).Append("\n");
            sb.Append("  AcquistiCampo3: ").Append(AcquistiCampo3).Append("\n");
            sb.Append("  AcquistiCampo4: ").Append(AcquistiCampo4).Append("\n");
            sb.Append("}\n");
            return sb.ToString();
        }

        /// <summary>
        /// Returns the JSON string presentation of the object
        /// </summary>
        /// <returns>JSON string presentation of the object</returns>
        public virtual string ToJson()
        {
            return Newtonsoft.Json.JsonConvert.SerializeObject(this, Newtonsoft.Json.Formatting.Indented);
        }

        /// <summary>
        /// To validate all properties of the instance
        /// </summary>
        /// <param name="validationContext">Validation context</param>
        /// <returns>Validation Result</returns>
        IEnumerable<ValidationResult> IValidatableObject.Validate(ValidationContext validationContext)
        {
            yield break;
        }
    }

}

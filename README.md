# Scoreboard Live API Test
This is a very basic .NET console application to show examples of how to use the Scoreboard Live API. The solution is split into two projects.  The [ScoreboardApiLib](./ScoreboardApiLib) project contains a simple implementation of the most common operations and data objects used when registering and changing data on the server.

The [ApiHelper class](./ScoreboardApiLib/ApiHelper.cs) contains a number of functions to register a device, test a device, add court, create a match etc.

The [ScoreboardLiveApiExample](./ScoreboardLiveApiExample) project contains the user interactions and handles saving/loading keys.

*Note that the API is a work in progress and this is just an example of what can be done with it. Only the API functions used by this solution are documented here.*

For a list of changes check the [Changelog](#Changelog) at the end of this file.

# Scoreboard Live API Reference
The API is REST-based, but uses only GET or POST. Parameters are sent as form data (`application/x-www-form-urlencoded`). The return body is in JSON format.

Most functions only read their parameters from the POST body. Use POST unless the function is explicitly listed as accepting GET.

## Successfull API calls
When an API HTTP request returns as a success, the HTTP status code will always be 200. The returned body will be in JSON format, and will always have the 'success'-member set to 1:
```javascript
{
  success: 1,
  someData: {...}
}
```

Numeric values in returned objects (ID's, scores etc.) may be sent as JSON strings (`"12"` rather than `12`), so parse them accordingly.

## Bad API calls
If an API call fails, the HTTP status code for the return will be 400, 401, 403, 404, 429 or 500 depending on what happened:

* **400**: A parameter is missing or invalid, or the object asked for could not be found.
* **401**: Only used for browser sessions; not expected for device requests.
* **403**: The authorization is missing or invalid, or the device is not allowed to do this.
* **429**: Too many failed attempts (see [register_device](#register_device)).
* **404** and **500**: The return value might not be JSON, but a plain HTML standard server response.

For the other responses, the return body will be in JSON format, with a description of the error. The 'success'-member is always set to 0, and the errors encountered are found in the 'errors'-array:
```javascript
{
  success: 0,
  errors: [
    'The Tournament ID must be a number greater than 0',
    'The Start date must be in the format \'YYYY-MM-DD\''
  ]
}
```

# Authorization 
Most of the API calls requires authorization. Scoreboard Live uses HMAC to authorize HTTP-requests. Each application, or device as they are called here, must be registered with the Scoreboard Live server to be able to make API-calls that edit data on the server. When the device registers, it will receive an **activation code** (a six character string) and a **client token**. They are both required for authorization. See  [register_device](#register_device). The activation code and client token should be saved by the application, to avoid having to re-register every time it is used.

A device is registered with a single unit, and can only edit data belonging to that unit.

When an API request requires authorization, the **Authorization**-header must be set. The value should be a string with the first six characters being the **activation code**, and the following being a lower case hex string representation of the HMAC-SHA256 code generated from the raw **body** of the request being sent, with the **client token** used as a HMAC key. Example of an **Authorization**-header:

```
Authorization: 94T0H86577ef386315bf7c967c40e49a1fb61e05c42dd96e1e2a30bcb78e72d41a4bb5
```

Since the HMAC is generated using only the body of the HTTP-request, the body should always contain some random element; just add some nonsense-named key with a random generated value.

# Data objects
Several functions return the same type of objects. Only the most useful members are listed here; the objects contain more.

## Match object
```javascript
{
  matchid: 1,
  tournamentid: 1,
  classid: 1,               // The tournament class this match belongs to
  category: 'ms',           // ms, ws, md, wd or xd
  classdescription: '...',
  sequencenumber: 1,        // Match number
  status: 'idle',           // idle, ongoing, team1won, team2won or nowinner
  starttime: '2026-01-31 10:00:00',
  umpire: '...',
  servicejudge: '...',
  tag: '...',
  team1player1name: '...',  // Same for team1player2, team2player1 and team2player2
  team1player1team: '...',
  team1set1: 21,            // Score for team 1 in set 1. Same for sets 1-5 and for team2
  team1special: 'none',     // none, walkover, disqualified or retired. Same for team2
  team1logo: '...',         // Relative path to the flag or logo image of team 1. Same for team2
}
```

## Tournament object
```javascript
{
  tournamentid: 1,
  parenttournamentid: null,
  name: '...',
  type: 'individual',       // individual, series, multiseries, seriescup or seriesroundrobin
  status: 'published',      // draft or published
  unitid: 1,
  startdate: '2026-01-31',
  enddate: '2026-01-31',
  scoresystem: '...',
  team1: '...',             // Team names, used by series tournaments
  team2: '...'
}
```

# API functions
## **get_units**
Get all available units (a unit is an organization or a club registered with Scoreboard Live).

* **URL:** /api/unit/get_units
* **Authorization**: none
* **Method**: GET or POST
* **Parameters**: none
* **Returns:**
    ```javascript
    {
      units: [ // List of all registered units
        { 
          unitid: 1,  // Unit id number
          name: '...' // Name of unit
        }
      ]
    }
    ```
---

## **get_uri**
Get the URL of the web socket server used for live updates.

* **URL:** /api/socketcontroller/get_uri
* **Authorization**: none
* **Method**: GET or POST
* **Parameters**: none
* **Returns:**
    ```javascript
    {
      uri: 'wss://...' // Web socket server URL
    }
    ```
---

## **register_device**
Register a device using an activation code. The activation code is generated from the *Device*-tab on the *Tournament* page on the Scoreboard Live web site. The code must be registered within 15 minutes after being generated. 

After too many failed attempts from the same IP address, this function will return a **429** response for 10 minutes.

* **URL:** /api/device/register_device
* **Authorization**: none
* **Method**: POST
* **Parameters**:
   * **activationCode**: Code to use to register device.
* **Returns:**
    ```javascript
    {
      device: {
        activationCode: 'ABC123', // the activation code used to register device
        clientToken: '...', // token to be used when generating HMAC
        serverToken: '...', // not used atm.
        unit: 1, // ID of the unit this device is registered with
        expiresAt: '2036-01-31 10:00:00' // when this registration expires
      }
    }
    ```
---

## **check_registration**
This function is used to test if a stored client token is still valid on the server. This is useful to make sure no old keys are being used by the application. If a request to this function returns a **200** response, the key is still valid. If it returns a **403**, the key is no longer valid and should be discarded. 

**Important!** *Any other response than 200 or 403 means the server could not handle the request and the key validity cannot be determined from this!*

* **URL:** /api/device/check_registration
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**: none
* **Returns:**
    ```javascript
    {}
    ```
---

## **get_tournaments**
Get all tournaments for the unit the device is registered with, with the most recent first. Draft tournaments are included.

* **URL:** /api/unit/get_tournaments
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **limit** (optional): max number of tournaments to return. Must be 1 or greater; leave out to get all tournaments.
* **Returns:**
    ```javascript
    {
      tournaments: [...] // Array with tournament objects
    }
    ```
---

## **get_tournament**
Get information on a specific tournament.

* **URL:** /api/tournament/get_tournament
* **Authorization**: none or HMAC (if the tournament has a status of anything but 'published' this call needs to be authorized)
* **Method**: POST
* **Parameters**:
   * **tournamentid**: ID of tournament to get data for.
* **Returns:**
    ```javascript
    {
      tournament: {} // Tournament object, or null if the tournament was not found
    }
    ```

---

## **get_courts**
Get court information for a unit, a tournament, a specific court or a selection of courts.

Depending on the parameters, the selection of courts returned varies:
- To get all courts registered on a unit, use an HMAC header, or supply a **unitid** parameter.
- To get all courts for the unit that owns a tournament, use the **tournamentid** parameter.
- To get information on one or many specific courts, use the **courtid** parameter.

It is not possible to combine parameters. If using the **tournamentid** or **courtid** parameters, request should be without HMAC header.

* **URL:** /api/court/get_courts
* **Authorization**: none/HMAC
* **Method**: GET or POST
* **Parameters**:
   * **unitid**       (optional): get all courts for the specified unit.
   * **tournamentid** (optional): get all courts for the specified tournament.
   * **courtid**      (optional): get court info for the specified court. This can also be an array, to get info on multiple courts.
   * **addmatchinfo** (optional): set to 1 to append current match data to court object.
   * **addvenueinfo** (optional): set to 1 to append venue data to court object.
   * **addimageinfo** (optional): set to 1 to append the court images to court object.
* **Returns:**
    ```javascript
    {
      courts: [ // Array with courts
        {
          courtid: 1,
          name: '...',
          matchid: 1,   // ID of the match assigned to this court, or null
          venueid: 1,
          venuename: '...',
          unitid: 1,
          venue: {}     // Only with addvenueinfo
        }
      ]
    }
    ```
---

## **assign_match**
Assign a match to a court, or clear a court.

* **URL:** /api/court/assign_match
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **courtid** (required): The ID of the court to assign match to.
   * **matchid** (required): The ID of the match to be assigned to a court. Set to 0 to clear the court.
* **Returns:**
    ```javascript
    {
      court: {} // The updated court object, with match and venue data
    }
    ```
---

## **create_match**
Creates a match. If no **classid** is supplied, this creates an 'on-the-fly' match (a match that is not associated with any specific tournament class).

* **URL:** /api/match/create_match
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **tournamentid**: (optional) The ID of the tournament to add this match to. If not provided, the best suited currently running tournament will be used.
   * **classid**: (optional) The ID of a round robin class to add this match to. The class must belong to the tournament, and have the same category as the match.
   * **category**: (required) The match category. Must be one of the following: 
     * **ms**: Men's singles
     * **ws**: Women's singles
     * **md**: Men's doubles
     * **wd**: Women's doubles
     * **xd**: Mixed doubles
   * **classdescription**: (optional) A short description of this match (max 255 characters). Only used when no **classid** is supplied.
   * **umpire**: (optional) Name of the umpire
   * **servicejudge** (optional) Name of the service judge
   * **sequencenumber** (optional) Match number
   * **tag** (optional) A 64 character tag (pref. a hash) to help identify this match in some context (decided by whoever creates the match).
   * **starttime** (optional) Start time on the format *YYYY-MM-DD HH:MM*. This parameter is optional, but recommended since this match will not show properly in the match list if not set.
   * **team1player1name**: (optional) Player name of first player in first team
   * **team1player1team**: (optional) Team name of first player in first team
   * **team1player2name**: (optional) Player name of second player in first team
   * **team1player2team**: (optional) Team name of second player in first team
   * **team2player1name**: (optional) Player name of first player in second team
   * **team2player1team**: (optional) Team name of first player in second team
   * **team2player2name**: (optional) Player name of second player in second team
   * **team2player2team**: (optional) Team name of second player in second team
   * **team1flag**: (optional) Country code for the flag to show for the first team (for example *se*).
   * **team2flag**: (optional) Country code for the flag to show for the second team.

  For matches in a series tournament, **starttime** and **sequencenumber** are set by the server. The flags are ignored if the tournament has teams assigned to it; the team logos are used instead.
* **Returns:**
    ```javascript
    {
      match: {} // New match object
    }
    ```
---

## **update_match**
Update an existing match. Only the parameters supplied are changed. To change the players of a match, use [attach_player](#attach_player) and [detach_player](#detach_player).

* **URL:** /api/match/update_match
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **matchid**: (required) The ID of the match to update.
   * **category**: (optional) The match category (see [create_match](#create_match)). Only used for 'on-the-fly' matches.
   * **classdescription**: (optional) A short description of this match. Only used for 'on-the-fly' matches.
   * **umpire**: (optional) Name of the umpire
   * **servicejudge** (optional) Name of the service judge
   * **sequencenumber** (optional) Match number
   * **tag** (optional) A 64 character tag.
   * **starttime** (optional) Start time on the format *YYYY-MM-DD HH:MM*.
   * **team1flag**: (optional) Country code for the flag to show for the first team. Send an empty value to remove the flag.
   * **team2flag**: (optional) Country code for the flag to show for the second team. Send an empty value to remove the flag.
* **Returns:**
    ```javascript
    {
      match: {} // The updated match object
    }
    ```
---

## **attach_player**
Add a player to a match. Any player already at that position in the match is replaced.

* **URL:** /api/player/attach_player
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **matchid**: (required) The ID of the match to add the player to.
   * **playerIndex**: (required) The position of the player in the match:
     * **0**: First player in first team
     * **1**: Second player in first team
     * **2**: First player in second team
     * **3**: Second player in second team
   * **name**: (required) Player name
   * **team**: (optional) Team name of the player
* **Returns:**
    ```javascript
    {
      match: {} // The updated match object
    }
    ```
---

## **detach_player**
Remove a player from a match.

* **URL:** /api/player/detach_player
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **matchid**: (required) The ID of the match to remove the player from.
   * **playerIndex**: (required) The position of the player in the match (see [attach_player](#attach_player)).
* **Returns:**
    ```javascript
    {
      match: {} // The updated match object
    }
    ```
---

## **set_score**
Set the score of a match.

* **URL:** /api/match/set_score
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **matchid**: (required) The ID of the match to set the score for.
   * **team1set1** to **team1set5**: (optional) The score of the first team in set 1 to 5.
   * **team2set1** to **team2set5**: (optional) The score of the second team in set 1 to 5.
   * **team1special**: (optional) Set if the first team lost the match for a special reason. Must be one of the following:
     * **none**: Nothing special
     * **walkover**: Walkover
     * **disqualified**: Disqualified
     * **retired**: Retired
   * **team2special**: (optional) Same as **team1special**, but for the second team.

  If a special parameter is left out, the current value on the server is not changed.
* **Returns:**
    ```javascript
    {
      match: {} // The updated match object
    }
    ```
---

## **get_matches**
Search for matches. One of **matchid**, **classid**, **tournamentid** or **tag** must be supplied. If no match is found, an empty array is returned.

* **URL:** /api/match/get_matches
* **Authorization**: None
* **Method**: POST
* **Parameters**:
   * **classid**: (optional): ID of class to get matches for. Cannot be used with other parameters.
   * **matchid**: (optional): Get a specific match using its match id. Cannot be used with other parameters.
   * **tournamentid** (optional): The ID of the tournament to find matches in. If used without *sequencenumber*, all matches in the tournament are returned.
   * **sequencenumber** (optional): The tournament match number to search for. Use together with *tournamentid*.
   * **tag** (optional): The match tag to search for. Must be a 64 character string.
* **Returns:**
    ```javascript
    {
      matches: [...] // Array with match objects
    }
    ```
---

## **add_class**
Create a tournament class. Either **tournamentid** or **parentclass** must be supplied.

* **URL:** /api/tournament/add_class
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **tournamentid**: (optional) The ID of the tournament to add the class to.
   * **parentclass**: (optional) The ID of the parent class, if this class is a sub class to another class. The class is added to the same tournament as the parent class.
   * **classtype**: (required) The type of class. Must be one of the following:
     * **cup**: Elimination (cup) class
     * **roundrobin**: Round robin class
     * **singlegame**: A class with a single match
   * **category**: The class category (see [create_match](#create_match)). Required unless **parentclass** is supplied.
   * **description**: (optional) Name of the class (max 127 characters).
   * **size**: (optional) The size of the class, 2 to 128. Defaults to 8.
* **Returns:**
    ```javascript
    {
      class: {
        classid: 1,
        tournamentid: 1,
        parentclass: null,
        classtype: 'cup',
        category: 'ms',
        description: '...',
        size: 8
      }
    }
    ```
---

## **create_link**
Create a link from a class to a match. The player or pair that ends up at the place **sourceplace** in the class **sourceclass** is moved on to play as **targetteam** in the match **targetmatch**.

* **URL:** /api/tournament/create_link
* **Authorization**: HMAC
* **Method**: POST
* **Parameters**:
   * **sourceclass**: (required) The ID of the class to link from.
   * **sourceplace**: (required) The place in the source class to link from (1 or greater).
   * **targetmatch**: (required) The ID of the match to link to.
   * **targetteam**: (required) The team in the target match to link to. Must be *team1* or *team2*.
* **Returns:**
    ```javascript
    {
      link: {
        linkid: 1,
        sourceclass: 1,
        sourceplace: 1,
        targetmatch: 1,
        targetteam: 'team1'
      }
    }
    ```
---

# Changelog

#### 2026-12-09
* The key stores (**LocalKeyStore** and **LocalDomainKeyStore**) are now saved as json instead of using the *BinaryFormatter*, which is removed in .NET 9 and later. Key store files saved by older versions can still be loaded when running on .NET 8, and are converted to json the next time they are saved.
* The expiry time of a device is now read from the server response.
* API documentation brought up to date with the server:
  * Add documentation for *get_uri*, *update_match*, *attach_player*, *detach_player*, *set_score*, *add_class* and *create_link*.
  * *create_match*: the description parameter is named *classdescription*. Add the *classid*, *team1flag* and *team2flag* parameters.
  * *get_matches* returns a *matches* array.
  * *get_tournament* must be called using POST, and returns a single tournament object.
  * *assign_match* returns the updated court.

#### 2025-04-19
* Make all projects use the Nullable context.

#### 2024-07-10
* All projects now target .NET 8.0

#### 2022-11-04
* Create a new key store, **LocalDomainKeyStore**, fixing the issue of identical Unit ID's in device information when using different web URL's.

#### 2022-10-14
* Add tag to match objects. The tag must be a 64 character string to identify the match.

#### 2020-06-16
* Now using *System.Text.Json* instead of *Newtonsoft.Json* for response parsing.
* API method *api/match/create_onthefly_match* renamed *api/match/create_match*

-- 1. Ensure we have users to act as Owners
IF NOT EXISTS (SELECT 1 FROM [User] WHERE ID = 'O1')
BEGIN
    INSERT INTO [User] (ID, Name, Email, Password, Phone, Role)
    VALUES 
    ('O1', 'Ahmed Owner', 'ahmed@example.com', 'hashed_pass', '01012345678', 1),
    ('O2', 'Sara Owner', 'sara@example.com', 'hashed_pass', '01012345679', 1),
    ('O3', 'Mona Owner', 'mona@example.com', 'hashed_pass', '01012345680', 1),
    ('O4', 'Omar Owner', 'omar@example.com', 'hashed_pass', '01012345681', 1),
    ('O5', 'Zain Owner', 'zain@example.com', 'hashed_pass', '01012345682', 1);
END

-- 2. Seed Properties
DECLARE @i INT = 1;
WHILE @i <= 1000
BEGIN
    DECLARE @OwnerID VARCHAR(50) = 'O' + CAST((ABS(CHECKSUM(NEWID())) % 5) + 1 AS VARCHAR);
    
    DECLARE @City VARCHAR(50) = (SELECT TOP 1 v FROM (VALUES 
        ('Cairo'),('Alexandria'),('Giza'),('New Cairo'), 
        ('Heliopolis'),('6th October'),('Mansoura'),('Tanta'), 
        ('Ismailia'),('Sheikh Zayed')
    ) AS T(v) ORDER BY NEWID());

    DECLARE @Type INT = ABS(CHECKSUM(NEWID())) % 6;
    DECLARE @Status INT = ABS(CHECKSUM(NEWID())) % 3;
    DECLARE @Price DECIMAL(18,2) = (ABS(CHECKSUM(NEWID())) % 9000000) + 400000;
    DECLARE @Rooms INT = (ABS(CHECKSUM(NEWID())) % 6) + 1;
    DECLARE @Bath INT = (ABS(CHECKSUM(NEWID())) % 5) + 1;
    DECLARE @Area FLOAT = (ABS(CHECKSUM(NEWID())) % 700) + 50;

    DECLARE @PropertyID VARCHAR(450) = 'P' + CAST(@i AS VARCHAR);
    DECLARE @Address VARCHAR(255) = @City + ' District ' + CAST(@i AS VARCHAR);

    -- Fixed Image URL (Placeholder service)
    DECLARE @ImageUrl VARCHAR(300) = 'https://picsum.photos/seed/' + @PropertyID + '/800/600';

    INSERT INTO [Property] 
        (ID, OwnerID, Price, Address, AvailableRooms, Type, Status, City, BedRooms, BathRooms, Area, CreatedAt)
    VALUES 
        (@PropertyID, @OwnerID, @Price, @Address, @Rooms, @Type, @Status, @City, @Rooms, @Bath, @Area, GETDATE());

    -- Seed PropertyImage
    INSERT INTO [PropertyImage] (ID, PropertyID, ImageURL, UploadDate)
    VALUES 
        ('IMG' + CAST(@i AS VARCHAR), @PropertyID, @ImageUrl, GETDATE());

    SET @i = @i + 1;
END;